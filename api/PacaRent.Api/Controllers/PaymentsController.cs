using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PacaRent.Api.Extensions;
using PacaRent.Api.Models;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Core.Options;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Controllers;

[Route("api/v1/payments")]
public class PaymentsController(
    PacaRentDbContext db,
    IPaymentGatewayService gateway,
    INotificationService notify,
    IAuditService audit,
    IOptionsMonitor<PacaRentSettings> settings,
    IOptions<DokuSettings> dokuOptions,
    ILogger<PaymentsController> logger) : ApiControllerBase, Microsoft.AspNetCore.Mvc.Filters.IActionFilter
{
    /// <summary>
    /// PacaRent tidak memproses pembayaran antar pengguna (bukan escrow, bukan perantara).
    /// Seluruh endpoint ini dimatikan kecuali kill switch LegacyBookingPaymentsEnabled dinyalakan
    /// (hanya untuk migrasi data lama). Tabel dan kode tetap ada supaya data historis utuh.
    /// </summary>
    public void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
    {
        if (settings.CurrentValue.LegacyBookingPaymentsEnabled) return;
        context.Result = new ObjectResult(new
        {
            code = "payments_disabled",
            message = "PacaRent tidak memproses pembayaran antar pengguna. Fitur ini sudah dinonaktifkan.",
        })
        { StatusCode = StatusCodes.Status410Gone };
    }

    public void OnActionExecuted(Microsoft.AspNetCore.Mvc.Filters.ActionExecutedContext context) { }

    [HttpPost("checkout/{bookingId:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Payment)]
    [Authorize]
    public async Task<IActionResult> Checkout(Guid bookingId, CancellationToken ct)
    {
        var userId = CurrentUserId;
        var booking = await db.Bookings
            .Include(b => b.User).ThenInclude(u => u.Profile)
            .Include(b => b.Payment)
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.UserId != userId) return ForbiddenError();
        if (settings.CurrentValue.SkipBookingPayment)
        {
            return ConflictError("payments_disabled", "Pembayaran belum aktif (early release).");
        }

        if (booking.Payment?.Status is PaymentStatus.Held or PaymentStatus.Released)
        {
            return ConflictError("already_paid", "Booking ini sudah dibayar.");
        }

        if (booking.Status != BookingStatus.Accepted)
        {
            return ConflictError("not_accepted", "Booking harus diterima mitra sebelum bayar.");
        }

        if (booking.TotalAmount <= 0)
        {
            return ConflictError("price_not_set", "Nominal belum diisi pendamping. Sepakati harga di chat dulu.");
        }

        var fee = BusinessRules.CalculatePlatformFee(booking.TotalAmount, settings.CurrentValue.PlatformFeePercent);
        var doku = dokuOptions.Value;
        var callback = doku.WebCallbackUrl.TrimEnd('/');
        var sep = callback.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        callback += $"{sep}from=doku&bookingId={bookingId:D}";

        var customerName = booking.User.Profile?.FullName ?? booking.User.Email ?? "PacaRent User";
        var customer = new DokuCustomer(booking.User.Id, customerName, booking.User.Email ?? "", booking.User.Phone);

        var checkout = await gateway.CreateCheckoutAsync(booking.Id, booking.TotalAmount, customer, callback, ct);

        var payment = booking.Payment;
        if (payment is null)
        {
            payment = new Payment
            {
                Id = Guid.NewGuid(),
                BookingId = bookingId,
                Amount = booking.TotalAmount,
                PlatformFee = fee,
                GatewayRef = checkout.GatewayRef,
                Status = PaymentStatus.Pending
            };
            db.Payments.Add(payment);
        }
        else
        {
            payment.Amount = booking.TotalAmount;
            payment.PlatformFee = fee;
            payment.GatewayRef = checkout.GatewayRef;
            payment.Status = PaymentStatus.Pending;
        }

        await db.SaveChangesAsync(ct);
        return Ok(new
        {
            checkoutUrl = checkout.CheckoutUrl,
            paymentId = payment.Id,
            amount = payment.Amount,
            platformFee = fee,
            invoiceNumber = checkout.InvoiceNumber,
            useMock = doku.UseSandboxMock,
        });
    }

    /// <summary>DOKU Checkout notification (sama pola header dnPeople).</summary>
    [HttpPost("webhook/doku")]
    [DisableRateLimiting]
    [AllowAnonymous]
    public Task<IActionResult> DokuWebhook(CancellationToken ct) => ProcessDokuWebhook(ct);

    [HttpPost("webhook")]
    [DisableRateLimiting]
    [AllowAnonymous]
    [Obsolete("Use POST /api/v1/payments/webhook/doku with DOKU Signature headers.")]
    public Task<IActionResult> WebhookLegacy(CancellationToken ct) => ProcessDokuWebhook(ct);

    private async Task<IActionResult> ProcessDokuWebhook(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(ct);
        var signature = Request.Headers["Signature"].FirstOrDefault();
        var requestId = Request.Headers["Request-Id"].FirstOrDefault() ?? "";
        var requestTimestamp = Request.Headers["Request-Timestamp"].FirstOrDefault() ?? "";
        // DOKU signs the exact path it called — use it from before the /api → /api/v1 rewrite.
        var requestTarget = HttpContext.Items[ApiVersioning.OriginalPathKey] as string ?? Request.Path.Value ?? "";

        if (!gateway.ValidateNotificationSignature(payload, signature, requestId, requestTimestamp, requestTarget))
        {
            return Unauthorized(new ApiError("invalid_signature", "Signature webhook DOKU tidak valid."));
        }

        var bookingIdStr = gateway.ParseBookingIdFromNotification(payload);
        var status = gateway.ParseTransactionStatusFromNotification(payload);
        if (!Guid.TryParse(bookingIdStr, out var bookingId))
        {
            return BadRequestError("invalid_payload", "Invoice / booking tidak dikenali.");
        }

        if (!string.Equals(status, "SUCCESS", StringComparison.OrdinalIgnoreCase))
        {
            return Ok(new { received = true, ignored = status });
        }

        var expected = await db.Payments.AsNoTracking()
            .Where(p => p.BookingId == bookingId)
            .Select(p => (decimal?)p.Amount)
            .FirstOrDefaultAsync(ct);
        var notifiedAmount = gateway.ParseAmountFromNotification(payload);
        if (expected is not null && notifiedAmount is not null && notifiedAmount != (long)decimal.Truncate(expected.Value))
        {
            logger.LogWarning("DOKU amount mismatch booking={BookingId} expected={Expected} got={Got}", bookingId, expected, notifiedAmount);
            await audit.LogAsync(null, "payment_amount_mismatch", "booking", bookingId.ToString(),
                new { expected, notifiedAmount }, ct);
            return UnprocessableEntity(new ApiError("amount_mismatch", "Nominal pembayaran tidak cocok."));
        }

        var applied = await ApplySuccessfulPaymentAsync(bookingId, payload, ct);
        if (!applied) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");

        return Ok(new { received = true });
    }

    /// <summary>Sinkron status setelah redirect dari halaman DOKU (polling Check Status API).</summary>
    [HttpPost("sync/{bookingId:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Payment)]
    [Authorize]
    public async Task<IActionResult> Sync(Guid bookingId, CancellationToken ct)
    {
        var userId = CurrentUserId;
        var booking = await db.Bookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookingId, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.UserId != userId) return ForbiddenError();
        if (booking.Status == BookingStatus.Paid) return Ok(new { status = "paid" });

        var invoice = DokuInvoice.ForBooking(bookingId);
        var remote = await gateway.QueryOrderStatusAsync(invoice, ct);
        if (string.Equals(remote, "SUCCESS", StringComparison.OrdinalIgnoreCase))
        {
            await ApplySuccessfulPaymentAsync(bookingId, $"{{\"sync\":true,\"invoice\":\"{invoice}\"}}", ct);
            return Ok(new { status = "paid" });
        }

        return Ok(new { status = remote ?? "pending" });
    }

    /// <summary>Simulate successful payment in sandbox (development only — the production
    /// startup guard refuses to boot with Doku:UseSandboxMock=true).</summary>
    [HttpPost("mock/complete/{bookingId:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Payment)]
    [Authorize]
    public async Task<IActionResult> MockComplete(Guid bookingId, CancellationToken ct)
    {
        if (!dokuOptions.Value.UseSandboxMock)
        {
            return NotFoundError("mock_disabled", "Mock payment hanya saat Doku__UseSandboxMock=true.");
        }

        var userId = CurrentUserId;
        var booking = await db.Bookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookingId, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.UserId != userId) return ForbiddenError();
        if (booking.Status != BookingStatus.Accepted && booking.Status != BookingStatus.Paid)
        {
            return ConflictError("not_accepted", "Booking harus diterima mitra sebelum bayar.");
        }

        await ApplySuccessfulPaymentAsync(bookingId, "{\"mock\":true}", ct);
        var updated = await db.Bookings.AsNoTracking()
            .Include(b => b.Category).Include(b => b.Payment)
            .FirstAsync(b => b.Id == bookingId, ct);
        return Ok(updated.ToDto());
    }

    /// <summary>Idempotent: replays of the same notification are no-ops.</summary>
    private async Task<bool> ApplySuccessfulPaymentAsync(Guid bookingId, string auditPayload, CancellationToken ct)
    {
        var booking = await db.Bookings.Include(b => b.Payment).FirstOrDefaultAsync(b => b.Id == bookingId, ct);
        if (booking is null) return false;
        if (booking.Payment?.Status is PaymentStatus.Held or PaymentStatus.Released or PaymentStatus.Refunded)
        {
            return true;
        }

        var now = DateTime.UtcNow;
        var fee = BusinessRules.CalculatePlatformFee(booking.TotalAmount, settings.CurrentValue.PlatformFeePercent);
        if (booking.Payment is null)
        {
            booking.Payment = new Payment
            {
                Id = Guid.NewGuid(),
                BookingId = bookingId,
                Amount = booking.TotalAmount,
                PlatformFee = fee,
                GatewayRef = DokuInvoice.ForBooking(bookingId)
            };
            db.Payments.Add(booking.Payment);
        }

        booking.Payment.Status = PaymentStatus.Held;
        booking.Payment.HeldAt = now;

        // Money arrived for a booking that's no longer payable (cancelled/expired meanwhile):
        // keep it held and flag it for an admin refund instead of resurrecting the booking.
        var payable = BusinessRules.CanTransition(booking.Status, BookingStatus.Paid);
        if (payable)
        {
            booking.Status = BookingStatus.Paid;
        }

        await db.SaveChangesAsync(ct);

        if (!payable)
        {
            logger.LogWarning("Payment received for booking {BookingId} in status {Status}", bookingId, booking.Status);
            await db.NotifyAdminsAsync(notify, NotificationType.Payment, "Pembayaran perlu refund",
                $"Pembayaran masuk untuk booking {bookingId} yang berstatus {booking.Status}. Refund manual.", ct);
            await audit.LogAsync(null, "payment_received_inactive_booking", "payment", booking.Payment.Id.ToString(), auditPayload, ct);
            return true;
        }

        await notify.NotifyAsync(booking.UserId, NotificationType.Payment, "Pembayaran berhasil", "Booking sudah dibayar. Siap jalan!", ct);
        await notify.NotifyAsync(booking.PartnerId, NotificationType.Payment, "Pembayaran diterima", "Booking sudah dibayar.", ct);
        await audit.LogAsync(null, "payment_settled", "payment", booking.Payment.Id.ToString(), auditPayload, ct);
        return true;
    }
}
