using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PacaRent.Api.Extensions;
using PacaRent.Core.Enums;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Controllers;

/// <summary>Talent Center: ketersediaan, kelengkapan profil, ringkasan aktivitas. Tidak ada pendapatan/saldo/payout.</summary>
[Route("api/v1/talent")]
[Authorize(Roles = nameof(UserRole.Partner))]
public class TalentController(PacaRentDbContext db, IAuditService audit) : ApiControllerBase
{
    [HttpGet("me/center")]
    public async Task<IActionResult> Center(CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var now = DateTime.UtcNow;

        var user = await db.Users.AsNoTracking().Include(u => u.Profile).Include(u => u.PartnerProfile!).ThenInclude(p => p.PartnerCategories)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);
        var pp = user?.PartnerProfile;
        if (user is null || pp is null) return NotFoundError("partner_not_found", "Profil talent tidak ditemukan.");

        var gallery = await db.GalleryPhotos.CountAsync(g => g.PartnerId == userId && g.ModerationStatus != 2, ct);
        var completeness = ProfileCompleteness.Compute(
            hasPhoto: !string.IsNullOrEmpty(user.Profile?.PhotoUrl),
            hasBio: !string.IsNullOrWhiteSpace(pp.Bio), bioLength: pp.Bio?.Trim().Length ?? 0,
            hasCategory: pp.PartnerCategories.Count > 0,
            hasServices: !string.IsNullOrWhiteSpace(pp.ServicesJson) && pp.ServicesJson != "[]",
            hasCity: !string.IsNullOrWhiteSpace(user.Profile?.City),
            galleryCount: gallery,
            verified: pp.VerificationStatus == VerificationStatus.Approved);

        var since7 = now.AddDays(-7);
        var since30 = now.AddDays(-30);
        var views7 = await db.ProfileViews.CountAsync(v => v.PartnerId == userId && v.CreatedAt >= since7, ct);
        var views30 = await db.ProfileViews.CountAsync(v => v.PartnerId == userId && v.CreatedAt >= since30, ct);
        var favorites = await db.FavoriteTalents.CountAsync(f => f.PartnerId == userId, ct);
        var pendingRequests = await db.Bookings.CountAsync(b => b.PartnerId == userId && b.Status == BookingStatus.PendingPartner, ct);
        var upcoming = await db.Bookings.CountAsync(b => b.PartnerId == userId && b.Status == BookingStatus.Accepted && b.ScheduledAt >= now, ct);
        var completed = await db.Bookings.CountAsync(b => b.PartnerId == userId && b.Status == BookingStatus.Completed, ct);
        var chatRequests = await db.Conversations.CountAsync(c => c.PartnerId == userId && c.RequestStatus == 0, ct);
        var ratings = await db.Reviews.AsNoTracking().Where(r => r.TargetId == userId).Select(r => r.Rating).ToListAsync(ct);

        return Ok(new
        {
            verification = pp.VerificationStatus.ToString().ToLowerInvariant(),
            availability = new { status = AvailabilityRules.ApiName(pp.AvailabilityStatus), pausedUntil = pp.PausedUntil },
            completeness = new { score = completeness.Score, missing = completeness.Missing },
            activity = new { views7, views30, favorites, pendingRequests, upcoming, completed, chatRequests },
            reviews = new { count = ratings.Count, average = ratings.Count == 0 ? (double?)null : Math.Round(ratings.Average(), 2) },
        });
    }

    public record AvailabilityRequest(string Status, DateTime? PausedUntil);

    [HttpPut("me/availability")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> SetAvailability([FromBody] AvailabilityRequest req, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var status = req.Status?.Trim().ToLowerInvariant() switch
        {
            "available" => AvailabilityRules.Available,
            "busy" => AvailabilityRules.Busy,
            "temporarily_unavailable" => AvailabilityRules.TemporarilyUnavailable,
            _ => -1,
        };
        if (status < 0) return BadRequestError("invalid_status", "Status harus available, busy, atau temporarily_unavailable.");

        var pausedUntil = req.PausedUntil?.ToUniversalTime();
        if (status != AvailabilityRules.Available && pausedUntil is { } p && (p <= DateTime.UtcNow || p > DateTime.UtcNow.AddDays(90)))
        {
            return BadRequestError("invalid_pause", "Jeda harus di masa depan dan maksimal 90 hari.");
        }

        var pp = await db.PartnerProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);
        if (pp is null) return NotFoundError("partner_not_found", "Profil talent tidak ditemukan.");
        pp.AvailabilityStatus = status;
        pp.PausedUntil = status == AvailabilityRules.Available ? null : pausedUntil;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(userId, "set_availability", "partner_profile", userId.ToString(), new { status = AvailabilityRules.ApiName(status) }, ct);
        return Ok(new { status = AvailabilityRules.ApiName(status), pausedUntil = pp.PausedUntil });
    }
}
