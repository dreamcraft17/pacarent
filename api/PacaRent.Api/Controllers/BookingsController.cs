using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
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

/// <summary>
/// Booking lifecycle. Every status change goes through <see cref="BusinessRules"/>
/// (CanTransition / DecideCancellation / CanComplete / CanDispute) — controllers never
/// assign a status the rules haven't approved.
/// </summary>
[Route("api/v1/bookings")]
[Authorize]
public class BookingsController(
    PacaRentDbContext db,
    INotificationService notify,
    IAuditService audit,
    IOptionsMonitor<PacaRentSettings> settings) : ApiControllerBase
{
    private const int MaxChatPage = 500;

    /// <summary>Bookings where the caller is the customer or the partner.
    /// <c>role=customer|partner</c> narrows it. Paged; total in <c>X-Total-Count</c>.</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? role,
        [FromQuery] int? limit,
        [FromQuery] int? offset,
        CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var (take, skip) = Page(limit, offset);

        var normalizedRole = role?.Trim().ToLowerInvariant();
        if (normalizedRole is not (null or "" or "customer" or "partner"))
        {
            return BadRequestError("invalid_role", "role harus customer atau partner.");
        }

        IQueryable<Booking> q = db.Bookings.AsNoTracking();
        q = normalizedRole switch
        {
            "customer" => q.Where(b => b.UserId == userId),
            "partner" => q.Where(b => b.PartnerId == userId),
            _ => q.Where(b => b.UserId == userId || b.PartnerId == userId),
        };

        var total = await q.CountAsync(ct);
        var items = await q
            .Include(b => b.Category)
            .Include(b => b.Payment)
            .OrderByDescending(b => b.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        SetTotalCount(total);
        return Ok(items.Select(b => b.ToDto()).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var userId = CurrentUserId;
        var booking = await db.Bookings.AsNoTracking()
            .Include(b => b.Category)
            .Include(b => b.Payment)
            .FirstOrDefaultAsync(b => b.Id == id, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.UserId != userId && booking.PartnerId != userId) return ForbiddenError();
        return Ok(booking.ToDto());
    }

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Create([FromBody] CreateBookingRequest req, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var now = DateTime.UtcNow;

        if (!BusinessRules.IsValidMeetingLocation(req.MeetingLocation))
        {
            return BadRequest(new ApiError("location_invalid", "Isi lokasi pertemuan (min. 3 karakter)."));
        }

        if (!BusinessRules.IsValidDuration(req.DurationHours))
        {
            return BadRequest(new ApiError("duration_invalid",
                $"Durasi {BusinessRules.MinBookingDurationHours}–{BusinessRules.MaxBookingDurationHours} jam."));
        }

        var scheduledAt = req.ScheduledAt.ToUniversalTime();
        if (scheduledAt <= now)
        {
            return BadRequest(new ApiError("schedule_in_past", "Jadwal harus di masa depan."));
        }

        if (req.PartnerId == userId)
        {
            return BadRequest(new ApiError("invalid_partner", "Tidak bisa booking diri sendiri."));
        }

        // AsNoTracking matters: a tracked partner would be fixed up into booking.Partner by EF.
        var partner = await db.Users.AsNoTracking()
            .Include(u => u.PartnerProfile!).ThenInclude(p => p.PartnerCategories)
            .FirstOrDefaultAsync(u => u.Id == req.PartnerId && u.Role == UserRole.Partner && u.Status == UserStatus.Active, ct);
        if (partner?.PartnerProfile?.VerificationStatus != VerificationStatus.Approved)
        {
            return BadRequest(new ApiError("partner_unavailable", "Mitra tidak tersedia."));
        }

        var category = await db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == req.CategoryId && c.IsActive, ct);
        if (category is null || partner.PartnerProfile.PartnerCategories.All(pc => pc.CategoryId != req.CategoryId))
        {
            return BadRequest(new ApiError("category_not_offered", "Pendamping ini tidak menyediakan kategori itu."));
        }

        var subscription = await db.GetEntitledSubscriptionAsync(userId.Value, now, ct);
        var tier = BusinessRules.EffectiveTier(subscription, now);
        var activeCount = await db.Bookings.CountAsync(
            b => b.UserId == userId && BusinessRules.ActiveBookingStatuses.Contains(b.Status), ct);
        var cap = BusinessRules.GetActiveBookingCap(tier);
        if (activeCount >= cap)
        {
            return Conflict(new ApiError(
                "booking_cap_reached",
                $"Kamu sudah punya {cap} booking aktif di paket Gratis. Upgrade ke Plus di halaman Membership untuk booking unlimited."));
        }

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            UserId = userId.Value,
            PartnerId = req.PartnerId,
            CategoryId = req.CategoryId,
            ScheduledAt = scheduledAt,
            DurationHours = req.DurationHours,
            MeetingLocation = req.MeetingLocation.Trim(),
            Notes = string.IsNullOrWhiteSpace(req.Notes) ? null : req.Notes.Trim(),
            Status = BookingStatus.PendingPartner,
            PartnerRespondBy = now.AddHours(BusinessRules.PartnerResponseHours),
            TotalAmount = 0m,
            ChatJson = "[]",
            IsPriorityBooking = tier == SubscriptionTier.Pro
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync(ct);
        await notify.NotifyAsync(req.PartnerId, NotificationType.Booking, "Booking baru", "Anda menerima permintaan booking baru.", ct);
        await audit.LogAsync(userId, "create_booking", "booking", booking.Id.ToString(), null, ct);

        booking.Category = category;
        return Created($"{ApiVersioning.Prefix}/bookings/{booking.Id}", booking.ToDto());
    }

    [HttpGet("{id:guid}/chat")]
    public async Task<IActionResult> Chat(Guid id, [FromQuery] DateTime? after, CancellationToken ct)
    {
        var userId = CurrentUserId;
        var booking = await db.Bookings.AsNoTracking()
            .Select(b => new { b.Id, b.UserId, b.PartnerId })
            .FirstOrDefaultAsync(b => b.Id == id, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.UserId != userId && booking.PartnerId != userId) return ForbiddenError();

        var q = db.Messages.AsNoTracking().Where(m => m.BookingId == id);
        if (after is not null)
        {
            var afterUtc = after.Value.ToUniversalTime();
            q = q.Where(m => m.SentAt > afterUtc);
        }

        // Latest N, returned oldest → newest.
        var messages = await q.OrderByDescending(m => m.SentAt).Take(MaxChatPage).ToListAsync(ct);
        return Ok(messages.OrderBy(m => m.SentAt).Select(m => m.ToDto()).ToList());
    }

    [HttpPost("{id:guid}/chat")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> SendChat(Guid id, [FromBody] SendChatMessageRequest req, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var text = req.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text) || text.Length > BusinessRules.MaxChatMessageLength)
        {
            return BadRequestError("invalid_message", "Pesan wajib diisi dan maksimal 2.000 karakter.");
        }

        var booking = await db.Bookings.AsNoTracking()
            .Select(b => new { b.Id, b.UserId, b.PartnerId, b.Status })
            .FirstOrDefaultAsync(b => b.Id == id, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.UserId != userId && booking.PartnerId != userId) return ForbiddenError();
        if (booking.Status is BookingStatus.Cancelled or BookingStatus.Refunded)
        {
            return ConflictError("chat_closed", "Chat ditutup karena booking sudah dibatalkan.");
        }

        // Append-only insert — concurrent sends can no longer overwrite each other.
        var message = new Message
        {
            Id = Guid.NewGuid(),
            BookingId = id,
            SenderId = userId.Value,
            Text = text,
            SentAt = DateTime.UtcNow,
        };
        db.Messages.Add(message);
        await db.SaveChangesAsync(ct);

        var recipientId = booking.UserId == userId ? booking.PartnerId : booking.UserId;
        await notify.NotifyAsync(recipientId, NotificationType.Booking, "Pesan baru", "Ada pesan baru di chat booking kamu.", ct);
        await audit.LogAsync(userId, "send_booking_chat", "booking", id.ToString(), new { messageId = message.Id }, ct);
        return Created($"{ApiVersioning.Prefix}/bookings/{id}/chat", message.ToDto());
    }

    /// <summary>Partner accepts. Optional body <c>{ totalAmount }</c> = agreed price (IDR).</summary>
    [HttpPost("{id:guid}/accept")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Accept(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AcceptBookingRequest? req,
        CancellationToken ct)
    {
        var userId = CurrentUserId;
        var now = DateTime.UtcNow;
        var booking = await LoadBookingAsync(id, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.PartnerId != userId) return ForbiddenError("Hanya pendamping yang bisa menerima booking.");
        if (!BusinessRules.CanTransition(booking.Status, BookingStatus.Accepted))
        {
            return InvalidStatus(booking);
        }

        if (booking.ScheduledAt <= now)
        {
            return ConflictError("booking_expired", "Jadwal booking sudah lewat.");
        }

        if (req?.TotalAmount is { } amount)
        {
            if (amount <= 0 || amount > BusinessRules.MaxBookingAmountIdr)
            {
                return BadRequestError("amount_invalid", "Nominal harus lebih dari 0.");
            }

            booking.TotalAmount = decimal.Round(amount, 0, MidpointRounding.AwayFromZero);
        }

        booking.Status = settings.CurrentValue.SkipBookingPayment ? BookingStatus.Paid : BookingStatus.Accepted;
        await db.SaveChangesAsync(ct);
        await notify.NotifyAsync(booking.UserId, NotificationType.Booking, "Request diterima", "Pendamping menerima request kamu. Lanjutkan chat untuk merapikan detailnya.", ct);
        await audit.LogAsync(userId, "accept_booking", "booking", id.ToString(), new { booking.TotalAmount }, ct);
        return Ok(booking.ToDto());
    }

    [HttpPost("{id:guid}/reject")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Reject(Guid id, CancellationToken ct)
    {
        var userId = CurrentUserId;
        var booking = await LoadBookingAsync(id, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.PartnerId != userId) return ForbiddenError("Hanya pendamping yang bisa menolak booking.");
        // Reject only applies to a request that hasn't been answered yet — after that it's a cancel.
        if (booking.Status != BookingStatus.PendingPartner)
        {
            return InvalidStatus(booking);
        }

        booking.Status = BookingStatus.Cancelled;
        await db.SaveChangesAsync(ct);
        await notify.NotifyAsync(booking.UserId, NotificationType.Booking, "Booking ditolak", "Mitra menolak booking.", ct);
        await audit.LogAsync(userId, "reject_booking", "booking", id.ToString(), null, ct);
        return Ok(booking.ToDto());
    }

    [HttpPost("{id:guid}/complete")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken ct)
    {
        var userId = CurrentUserId;
        var now = DateTime.UtcNow;
        var booking = await LoadBookingAsync(id, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.UserId != userId && booking.PartnerId != userId) return ForbiddenError();

        var actorIsPartner = booking.PartnerId == userId;
        if (!BusinessRules.CanComplete(booking, actorIsPartner, now))
        {
            return actorIsPartner && booking.Status is BookingStatus.Paid or BookingStatus.InProgress
                ? ConflictError("too_early", "Pendamping baru bisa menandai selesai setelah jadwal berakhir.")
                : InvalidStatus(booking);
        }

        if (booking.Status == BookingStatus.Paid)
        {
            booking.Status = BookingStatus.InProgress; // Paid → InProgress → Completed
        }

        booking.Status = BookingStatus.Completed;
        booking.CompletedAt = now;
        booking.ClaimDeadline = now.AddHours(BusinessRules.ClaimWindowHours);
        // Held funds are released by the background job once the claim window passes
        // (unless someone opens a dispute first).

        await db.SaveChangesAsync(ct);
        await notify.NotifyAsync(booking.PartnerId, NotificationType.Booking, "Layanan selesai", "Booking ditandai selesai.", ct);
        await notify.NotifyAsync(booking.UserId, NotificationType.Booking, "Layanan selesai", "Terima kasih. Silakan beri ulasan.", ct);
        await audit.LogAsync(userId, "complete_booking", "booking", id.ToString(), null, ct);
        return Ok(new
        {
            booking = booking.ToDto(),
            emergency = new { settings.CurrentValue.EmergencyHelpUrl, settings.CurrentValue.EmergencyHelpLabel }
        });
    }

    [HttpPost("{id:guid}/cancel")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var userId = CurrentUserId;
        var now = DateTime.UtcNow;
        var booking = await LoadBookingAsync(id, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.UserId != userId && booking.PartnerId != userId) return ForbiddenError();

        var cancelledByPartner = booking.PartnerId == userId;
        var outcome = BusinessRules.DecideCancellation(booking, cancelledByPartner, now);
        if (outcome is null)
        {
            return ConflictError("cannot_cancel",
                "Booking ini sudah tidak bisa dibatalkan. Kalau ada masalah, buka dispute.",
                new { status = booking.Status });
        }

        booking.Status = outcome.BookingStatus;
        if (booking.Payment is not null && outcome.PaymentStatus is { } paymentStatus)
        {
            booking.Payment.Status = paymentStatus;
            if (paymentStatus == PaymentStatus.Released)
            {
                booking.Payment.ReleasedAt = now;
            }
        }

        await db.SaveChangesAsync(ct);
        var otherParty = cancelledByPartner ? booking.UserId : booking.PartnerId;
        await notify.NotifyAsync(otherParty, NotificationType.Booking, "Booking dibatalkan", "Booking kamu dibatalkan oleh pihak lain.", ct);
        await audit.LogAsync(userId, "cancel_booking", "booking", id.ToString(),
            new { outcome.RefundPercent, cancelledByPartner, paymentStatus = outcome.PaymentStatus }, ct);
        return Ok(new { booking = booking.ToDto(), refundPercent = outcome.RefundPercent });
    }

    /// <summary>Opens a dispute — freezes the auto-release of held funds until an admin resolves it.</summary>
    [HttpPost("{id:guid}/dispute")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Dispute(Guid id, [FromBody] DisputeBookingRequest req, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var now = DateTime.UtcNow;
        var booking = await LoadBookingAsync(id, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.UserId != userId && booking.PartnerId != userId) return ForbiddenError();
        if (!BusinessRules.CanDispute(booking, now))
        {
            return InvalidStatus(booking);
        }

        booking.Status = BookingStatus.Disputed;
        db.Reports.Add(new Report
        {
            Id = Guid.NewGuid(),
            ReporterId = userId.Value,
            TargetType = ReportTargetType.Booking,
            TargetId = booking.Id,
            Reason = "dispute",
            Description = req.Reason.Trim(),
            Status = ReportStatus.New,
        });
        await db.SaveChangesAsync(ct);

        await db.NotifyAdminsAsync(notify, NotificationType.Report, "Dispute booking", $"Booking {booking.Id} di-dispute.", ct);
        var otherParty = booking.UserId == userId ? booking.PartnerId : booking.UserId;
        await notify.NotifyAsync(otherParty, NotificationType.Booking, "Booking dalam peninjauan", "Ada laporan untuk booking ini. Tim kami akan meninjau.", ct);
        await audit.LogAsync(userId, "dispute_booking", "booking", id.ToString(), null, ct);
        return Ok(booking.ToDto());
    }

    [HttpGet("policy/cancellation")]
    [AllowAnonymous]
    public IActionResult CancellationPolicy() => Ok(new
    {
        rules = new[] { 48, 24, 12, 0 }
            .Select(h => new { hoursBefore = h, refundPercent = BusinessRules.RefundPercentBeforeStart(h) }),
        partnerCancellationRefundPercent = 100,
    });

    private Task<Booking?> LoadBookingAsync(Guid id, CancellationToken ct) =>
        db.Bookings
            .Include(b => b.Category)
            .Include(b => b.Payment)
            .FirstOrDefaultAsync(b => b.Id == id, ct);

    private ObjectResult InvalidStatus(Booking booking) =>
        ConflictError("invalid_status", "Status booking tidak valid untuk aksi ini.", new { status = booking.Status });
}
