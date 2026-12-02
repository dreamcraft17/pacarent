using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PacaRent.Api.Extensions;
using PacaRent.Api.Models;
using PacaRent.Core.Enums;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Controllers;

[Route("api/v1/admin")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class AdminController(
    PacaRentDbContext db,
    IDocumentStorageService documents,
    INotificationService notify,
    IAuditService audit,
    IPlatformSettingsService platformSettings,
    Microsoft.Extensions.Options.IOptionsMonitor<PacaRent.Core.Options.PacaRentSettings> pacaSettings) : ApiControllerBase
{
    /// <summary>Release/refund dana = fungsi escrow lama. Dimatikan; data pembayaran historis tetap bisa dibaca.</summary>
    private ObjectResult? LegacyPaymentsDisabled() =>
        pacaSettings.CurrentValue.LegacyBookingPaymentsEnabled
            ? null
            : new ObjectResult(new
            {
                code = "payments_disabled",
                message = "PacaRent tidak memproses pembayaran antar pengguna. Release dan refund sudah dinonaktifkan.",
            })
            { StatusCode = StatusCodes.Status410Gone };

    [HttpGet("settings")]
    public IActionResult GetSettings() => Ok(platformSettings.GetCurrent());

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings([FromBody] PlatformSettingsDto req, CancellationToken ct)
    {
        var before = platformSettings.GetCurrent();
        var updated = await platformSettings.UpdateAsync(req, ct);
        await audit.LogAsync(CurrentUserId, "update_platform_settings", "platform_settings", null, new { before, after = updated }, ct);
        return Ok(updated);
    }

    [HttpGet("partners/pending")]
    public async Task<IActionResult> PendingPartners([FromQuery] int? limit, [FromQuery] int? offset, CancellationToken ct)
    {
        var (take, skip) = Page(limit, offset);
        var q = db.PartnerProfiles.AsNoTracking().Where(p => p.VerificationStatus == VerificationStatus.Pending);
        var total = await q.CountAsync(ct);
        var items = await q
            .OrderBy(p => p.User.CreatedAt)
            .Skip(skip)
            .Take(take)
            .Include(p => p.User).ThenInclude(u => u.Profile)
            .Include(p => p.PartnerCategories).ThenInclude(pc => pc.Category)
            .ToListAsync(ct);

        SetTotalCount(total);
        return Ok(items.Select(p => new PendingPartnerDto(
            p.UserId,
            new PendingPartnerUserDto(p.User.Email, p.User.Phone, p.User.Profile?.ToPublicDto()),
            p.Bio,
            p.PartnerCategories.Select(pc => pc.Category.Name).ToList(),
            p.VerificationStatus,
            p.KtpFileRef is not null,
            p.SelfieFileRef is not null)).ToList());
    }

    [HttpPost("partners/{id:guid}/approve")]
    public async Task<IActionResult> ApprovePartner(Guid id, CancellationToken ct)
    {
        var profile = await db.PartnerProfiles.FirstOrDefaultAsync(p => p.UserId == id, ct);
        if (profile is null) return NotFoundError("partner_not_found", "Mitra tidak ditemukan.");
        profile.VerificationStatus = VerificationStatus.Approved;
        profile.VerifiedAt = DateTime.UtcNow;
        profile.RejectionReason = null;
        await db.SaveChangesAsync(ct);
        await notify.NotifyAsync(id, NotificationType.Verification, "Verifikasi disetujui", "Profil mitra Anda aktif.", ct);
        await audit.LogAsync(CurrentUserId, "approve_partner", "partner_profile", id.ToString(), null, ct);
        return Ok(profile.ToVerificationDto());
    }

    [HttpPost("partners/{id:guid}/reject")]
    public async Task<IActionResult> RejectPartner(Guid id, [FromBody] RejectPartnerRequest req, CancellationToken ct)
    {
        var profile = await db.PartnerProfiles.FirstOrDefaultAsync(p => p.UserId == id, ct);
        if (profile is null) return NotFoundError("partner_not_found", "Mitra tidak ditemukan.");
        profile.VerificationStatus = VerificationStatus.Rejected;
        profile.RejectionReason = req.Reason.Trim();
        await db.SaveChangesAsync(ct);
        await notify.NotifyAsync(id, NotificationType.Verification, "Verifikasi ditolak", profile.RejectionReason, ct);
        await audit.LogAsync(CurrentUserId, "reject_partner", "partner_profile", id.ToString(), new { reason = profile.RejectionReason }, ct);
        return Ok(profile.ToVerificationDto());
    }

    /// <summary>Decrypted KTP/selfie. Every access is audited (sensitive PII).</summary>
    [HttpGet("partners/{id:guid}/documents/{kind}")]
    public async Task<IActionResult> GetDocument(Guid id, string kind, CancellationToken ct)
    {
        var profile = await db.PartnerProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == id, ct);
        if (profile is null) return NotFoundError("partner_not_found", "Mitra tidak ditemukan.");
        var normalizedKind = kind.ToLowerInvariant();
        var fileRef = normalizedKind switch
        {
            "ktp" => profile.KtpFileRef,
            "selfie" => profile.SelfieFileRef,
            _ => null
        };
        if (fileRef is null) return NotFoundError("document_not_found", "Dokumen tidak ditemukan.");

        byte[] bytes;
        try
        {
            bytes = await documents.ReadDecryptedAsync(fileRef, ct);
        }
        catch (FileNotFoundException)
        {
            return NotFoundError("document_not_found", "Dokumen tidak ditemukan.");
        }

        await audit.LogAsync(CurrentUserId, "view_partner_document", "partner_profile", id.ToString(), new { kind = normalizedKind }, ct);
        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(bytes, DetectContentType(bytes), $"{normalizedKind}-{id:N}{Extension(bytes)}");
    }

    [HttpGet("reports")]
    public async Task<IActionResult> ListReports([FromQuery] int? limit, [FromQuery] int? offset, CancellationToken ct)
    {
        var (take, skip) = Page(limit, offset);
        var q = db.Reports.AsNoTracking();
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(r => r.CreatedAt).Skip(skip).Take(take).ToListAsync(ct);
        SetTotalCount(total);
        return Ok(items.Select(r => r.ToDto()).ToList());
    }

    [HttpPost("reports/{id:guid}/resolve")]
    public async Task<IActionResult> ResolveReport(Guid id, CancellationToken ct)
    {
        var report = await db.Reports.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (report is null) return NotFoundError("report_not_found", "Laporan tidak ditemukan.");
        report.Status = ReportStatus.Resolved;
        report.HandledBy = CurrentUserId;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(CurrentUserId, "resolve_report", "report", id.ToString(), null, ct);
        return Ok(report.ToDto());
    }

    /// <summary>Blocks the account: sessions revoked at once (the JWT check also rejects it on the
    /// next request), open bookings closed with held money refunded.</summary>
    [HttpPost("users/{id:guid}/block")]
    public async Task<IActionResult> BlockUser(Guid id, CancellationToken ct)
    {
        var actorId = CurrentUserId;
        if (id == actorId) return ConflictError("cannot_block_self", "Tidak bisa memblokir akun sendiri.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null) return NotFoundError("user_not_found", "Akun tidak ditemukan.");
        if (user.Role == UserRole.Admin) return ConflictError("cannot_block_admin", "Admin tidak bisa diblokir dari sini.");

        var now = DateTime.UtcNow;
        user.Status = UserStatus.Blocked;
        await db.RevokeAllRefreshTokensAsync(id, now, ct);
        var closed = await db.CloseOpenBookingsForUserAsync(id, ct);
        await db.SaveChangesAsync(ct);

        foreach (var b in closed)
        {
            var otherParty = b.UserId == id ? b.PartnerId : b.UserId;
            await notify.NotifyAsync(otherParty, NotificationType.Booking, "Booking dibatalkan",
                "Booking kamu dibatalkan karena akun pihak lain dinonaktifkan.", ct);
        }

        await audit.LogAsync(actorId, "block_user", "user", id.ToString(), new { closedBookings = closed.Count }, ct);
        return Ok(new { user.Id, user.Status });
    }

    [HttpGet("payments/pending-release")]
    public async Task<IActionResult> PendingRelease([FromQuery] int? limit, [FromQuery] int? offset, CancellationToken ct)
    {
        var (take, skip) = Page(limit, offset);
        var q = db.Payments.AsNoTracking().Where(p => p.Status == PaymentStatus.Held);
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(p => p.HeldAt).Skip(skip).Take(take).Include(p => p.Booking).ToListAsync(ct);
        SetTotalCount(total);
        return Ok(items.Select(p => p.ToAdminDto()).ToList());
    }

    /// <summary>Releases held funds to the partner. Only for completed or disputed bookings —
    /// releasing before the service happened would pay out for nothing.</summary>
    [HttpPost("payments/{id:guid}/release")]
    public async Task<IActionResult> ManualRelease(Guid id, CancellationToken ct)
    {
        if (LegacyPaymentsDisabled() is { } disabled) return disabled;
        var payment = await db.Payments.Include(p => p.Booking).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (payment is null) return NotFoundError("payment_not_found", "Pembayaran tidak ditemukan.");
        if (payment.Status != PaymentStatus.Held)
        {
            return ConflictError("payment_not_held", "Dana tidak dalam status ditahan.", new { status = payment.Status });
        }

        if (payment.Booking.Status is not (BookingStatus.Completed or BookingStatus.Disputed))
        {
            return ConflictError("booking_not_completed", "Dana hanya bisa dicairkan setelah layanan selesai.",
                new { bookingStatus = payment.Booking.Status });
        }

        var now = DateTime.UtcNow;
        payment.Status = PaymentStatus.Released;
        payment.ReleasedAt = now;
        if (payment.Booking.Status == BookingStatus.Disputed && BusinessRules.CanTransition(BookingStatus.Disputed, BookingStatus.Completed))
        {
            payment.Booking.Status = BookingStatus.Completed;
        }

        await db.SaveChangesAsync(ct);
        await notify.NotifyAsync(payment.Booking.PartnerId, NotificationType.Payment, "Dana dicairkan", "Pembayaran booking telah dicairkan.", ct);
        await audit.LogAsync(CurrentUserId, "manual_release", "payment", id.ToString(), null, ct);
        return Ok(payment.ToAdminDto());
    }

    /// <summary>Refunds held funds to the customer (dispute resolution, or money that arrived for a cancelled booking).</summary>
    [HttpPost("payments/{id:guid}/refund")]
    public async Task<IActionResult> ManualRefund(Guid id, CancellationToken ct)
    {
        if (LegacyPaymentsDisabled() is { } disabled) return disabled;
        var payment = await db.Payments.Include(p => p.Booking).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (payment is null) return NotFoundError("payment_not_found", "Pembayaran tidak ditemukan.");
        if (payment.Status != PaymentStatus.Held)
        {
            return ConflictError("payment_not_held", "Dana tidak dalam status ditahan.", new { status = payment.Status });
        }

        payment.Status = PaymentStatus.Refunded;
        payment.Booking.Status = BookingStatus.Refunded;
        await db.SaveChangesAsync(ct);
        await notify.NotifyAsync(payment.Booking.UserId, NotificationType.Payment, "Dana dikembalikan", "Pembayaran booking kamu direfund.", ct);
        await audit.LogAsync(CurrentUserId, "manual_refund", "payment", id.ToString(), null, ct);
        return Ok(payment.ToAdminDto());
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> AuditLogs([FromQuery] int? limit, [FromQuery] int? offset, CancellationToken ct)
    {
        var (take, skip) = Page(limit, offset, maxLimit: 200);
        var q = db.AuditLogs.AsNoTracking();
        var total = await q.CountAsync(ct);
        var logs = await q.OrderByDescending(l => l.CreatedAt).Skip(skip).Take(take).ToListAsync(ct);
        SetTotalCount(total);
        return Ok(logs.Select(l => l.ToDto()).ToList());
    }

    private static string DetectContentType(byte[] b)
    {
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        if (b.Length >= 4 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return "image/png";
        if (b.Length >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E') return "image/webp";
        if (b.Length >= 4 && b[0] == '%' && b[1] == 'P' && b[2] == 'D' && b[3] == 'F') return "application/pdf";
        return "application/octet-stream";
    }

    private static string Extension(byte[] b) => DetectContentType(b) switch
    {
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        "image/webp" => ".webp",
        "application/pdf" => ".pdf",
        _ => ".bin",
    };
}
