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

        if (await db.IsBlockedBetweenAsync(userId.Value, req.PartnerId, ct))
        {
            return StatusCode(403, new ApiError("blocked", "Tidak bisa mengajukan janji temu ke pengguna ini."));
        }

        if (!AvailabilityRules.AcceptsRequests(partner.PartnerProfile.AvailabilityStatus, partner.PartnerProfile.PausedUntil, now))
        {
            return Conflict(new ApiError("partner_not_accepting", "Talent ini lagi tidak menerima request."));
        }

        var category = await db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == req.CategoryId && c.IsActive, ct);
        if (category is null || partner.PartnerProfile.PartnerCategories.All(pc => pc.CategoryId != req.CategoryId))
        {
            return BadRequest(new ApiError("category_not_offered", "Pendamping ini tidak menyediakan kategori itu."));
        }

        var subscription = await db.GetEntitledSubscriptionAsync(userId.Value, now, ct);
        var tier = BusinessRules.EffectiveTier(subscription, now);
        var activeCount = await db.Bookings.CountAsync(
            b => b.UserId == userId && AppointmentLifecycle.SlotHolding.Contains(b.Status), ct);
        var cap = BusinessRules.GetActiveBookingCap(tier);
        if (activeCount >= cap)
        {
            return Conflict(new ApiError(
                "booking_cap_reached",
                $"Kamu sudah punya {cap} booking aktif di paket Gratis. Upgrade ke Plus di halaman Membership untuk booking unlimited."));
        }

        // Cegah janji temu bertabrakan, baik di sisi talent maupun di sisi customer.
        var windowStart = scheduledAt.AddHours(-AppointmentLifecycle.MaxDurationHours);
        var windowEnd = scheduledAt.AddHours(req.DurationHours);
        var nearby = await db.Bookings.AsNoTracking()
            .Where(b => (b.PartnerId == req.PartnerId || b.UserId == userId || b.PartnerId == userId)
                        && AppointmentLifecycle.SlotHolding.Contains(b.Status)
                        && b.ScheduledAt >= windowStart && b.ScheduledAt < windowEnd)
            .Select(b => new { b.PartnerId, b.UserId, b.ScheduledAt, b.DurationHours })
            .ToListAsync(ct);
        if (nearby.Any(b => AppointmentLifecycle.Overlaps(scheduledAt, req.DurationHours, b.ScheduledAt, b.DurationHours)))
        {
            return Conflict(new ApiError("slot_taken", "Jadwal itu bentrok dengan janji temu lain. Coba pilih jam yang berbeda."));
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
        await notify.NotifyAsync(req.PartnerId, NotificationType.Booking, "Request janji temu baru", "Ada yang ngajak janji temu. Cek dan jawab dalam 2 jam ya.", ct);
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
        if (!AppointmentLifecycle.CanTransition(booking.Status, BookingStatus.Accepted))
        {
            return InvalidStatus(booking);
        }

        if (booking.ScheduledAt <= now)
        {
            return ConflictError("booking_expired", "Jadwal janji temu sudah lewat.");
        }

        // req (termasuk totalAmount lama) sengaja diabaikan: PacaRent tidak mengatur harga.
        _ = req;
        booking.Status = BookingStatus.Accepted;
        await db.SaveChangesAsync(ct);
        await notify.NotifyAsync(booking.UserId, NotificationType.Booking, "Janji temu diterima", "Talent menerima ajakan kamu. Lanjut chat buat rapiin detailnya.", ct);
        await audit.LogAsync(userId, "accept_booking", "booking", id.ToString(), null, ct);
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

        booking.Status = BookingStatus.Declined;
        await db.SaveChangesAsync(ct);
        await notify.NotifyAsync(booking.UserId, NotificationType.Booking, "Janji temu ditolak", "Talent belum bisa untuk jadwal ini. Coba waktu lain atau talent lain.", ct);
        await audit.LogAsync(userId, "decline_appointment", "booking", id.ToString(), null, ct);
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

        if (!AppointmentLifecycle.CanTransition(booking.Status, BookingStatus.Completed))
        {
            return InvalidStatus(booking);
        }

        if (!AppointmentLifecycle.CanComplete(booking, now))
        {
            return ConflictError("too_early", "Janji temu baru bisa ditandai selesai setelah jadwalnya mulai.");
        }

        booking.Status = BookingStatus.Completed;
        booking.CompletedAt = now;

        await db.SaveChangesAsync(ct);
        var other = booking.PartnerId == userId ? booking.UserId : booking.PartnerId;
        await notify.NotifyAsync(other, NotificationType.Booking, "Janji temu selesai", "Janji temu ditandai selesai. Customer bisa kasih ulasan.", ct);
        await audit.LogAsync(userId, "complete_appointment", "booking", id.ToString(), null, ct);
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
        var booking = await LoadBookingAsync(id, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.UserId != userId && booking.PartnerId != userId) return ForbiddenError();

        if (!AppointmentLifecycle.CanCancel(booking))
        {
            return ConflictError("cannot_cancel",
                "Janji temu ini sudah tidak bisa dibatalkan. Kalau ada masalah, laporkan lewat Pusat Keamanan.",
                new { status = AppointmentLifecycle.ApiName(booking.Status) });
        }

        var cancelledByPartner = booking.PartnerId == userId;
        booking.Status = BookingStatus.Cancelled;
        await db.SaveChangesAsync(ct);
        var otherParty = cancelledByPartner ? booking.UserId : booking.PartnerId;
        await notify.NotifyAsync(otherParty, NotificationType.Booking, "Janji temu dibatalkan", "Janji temu kamu dibatalkan oleh pihak lain.", ct);
        await audit.LogAsync(userId, "cancel_appointment", "booking", id.ToString(), new { cancelledByPartner }, ct);
        return Ok(new { booking = booking.ToDto() });
    }

    /// <summary>Lapor pihak lain tidak datang. Hanya setelah jadwal + toleransi 30 menit. Admin menerima laporan untuk ditinjau.</summary>
    [HttpPost("{id:guid}/no-show")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> ReportNoShow(Guid id, [FromBody] DisputeBookingRequest req, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var now = DateTime.UtcNow;
        var booking = await LoadBookingAsync(id, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.UserId != userId && booking.PartnerId != userId) return ForbiddenError();
        if (!AppointmentLifecycle.CanTransition(booking.Status, BookingStatus.NoShowReported))
        {
            return InvalidStatus(booking);
        }

        if (!AppointmentLifecycle.CanReportNoShow(booking, now))
        {
            return ConflictError("too_early", "Laporan tidak datang baru bisa dikirim 30 menit setelah jadwal.");
        }

        booking.Status = BookingStatus.NoShowReported;
        db.Reports.Add(new Report
        {
            Id = Guid.NewGuid(),
            ReporterId = userId.Value,
            TargetType = ReportTargetType.Booking,
            TargetId = booking.Id,
            Reason = "no_show",
            Description = (req.Reason ?? "").Trim(),
            Status = ReportStatus.New,
        });
        await db.SaveChangesAsync(ct);

        await db.NotifyAdminsAsync(notify, NotificationType.Report, "Laporan tidak datang", $"Janji temu {booking.Id} dilaporkan tidak datang.", ct);
        var otherParty = booking.UserId == userId ? booking.PartnerId : booking.UserId;
        await notify.NotifyAsync(otherParty, NotificationType.Booking, "Janji temu dilaporkan", "Ada laporan tidak datang untuk janji temu ini. Tim kami akan meninjau.", ct);
        await audit.LogAsync(userId, "report_no_show", "booking", id.ToString(), null, ct);
        return Ok(booking.ToDto());
    }

    /// <summary>Alias lama untuk /no-show (klien lama). Perilaku sama.</summary>
    [HttpPost("{id:guid}/dispute")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public Task<IActionResult> Dispute(Guid id, [FromBody] DisputeBookingRequest req, CancellationToken ct) =>
        ReportNoShow(id, req, ct);

    private Task<Booking?> LoadBookingAsync(Guid id, CancellationToken ct) =>
        db.Bookings
            .Include(b => b.Category)
            .FirstOrDefaultAsync(b => b.Id == id, ct);

    private ObjectResult InvalidStatus(Booking booking) =>
        ConflictError("invalid_status", "Status booking tidak valid untuk aksi ini.", new { status = AppointmentLifecycle.ApiName(booking.Status) });
}
