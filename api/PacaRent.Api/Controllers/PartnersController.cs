using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PacaRent.Api.Extensions;
using PacaRent.Api.Models;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Controllers;

[Route("api/v1/partners")]
public class PartnersController(
    PacaRentDbContext db,
    IDocumentStorageService documents,
    INotificationService notify,
    IAuditService audit) : ApiControllerBase
{
    private const long MaxDocumentBytes = 5 * 1024 * 1024;
    private const int MaxServices = 20;
    private const int MaxServiceLength = 60;

    private static readonly HashSet<string> AllowedDocumentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp", "application/pdf",
    };

    /// <summary>Approved, active partners. Boosted partners first, then newest. Paged via
    /// <c>limit</c>/<c>offset</c>; total in <c>X-Total-Count</c>.</summary>
    [HttpGet]
    [EnableRateLimiting(RateLimitPolicies.Search)]
    [AllowAnonymous]
    public async Task<IActionResult> Search(
        [FromQuery] int? category,
        [FromQuery] string? city,
        [FromQuery] string? gender,
        [FromQuery] int? limit,
        [FromQuery] int? offset,
        CancellationToken ct)
    {
        var (take, skip) = Page(limit, offset);
        var now = DateTime.UtcNow;

        var query = db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Partner && u.Status == UserStatus.Active)
            .Where(u => u.Profile != null && u.PartnerProfile != null)
            .Where(u => u.PartnerProfile!.VerificationStatus == VerificationStatus.Approved);

        // Pengguna yang saling blokir tidak muncul di pencarian.
        var viewer = CurrentUserId;
        if (viewer is not null)
        {
            query = query.Where(u => !db.UserBlocks.Any(b => (b.BlockerId == viewer && b.BlockedId == u.Id) || (b.BlockerId == u.Id && b.BlockedId == viewer)));
        }

        if (category is not null)
        {
            query = query.Where(u => u.PartnerProfile!.PartnerCategories.Any(c => c.CategoryId == category));
        }

        if (!string.IsNullOrWhiteSpace(city))
        {
            var c = city.Trim().ToLowerInvariant();
            query = query.Where(u => u.Profile!.City.ToLower().Contains(c));
        }

        if (!string.IsNullOrWhiteSpace(gender))
        {
            if (!Enum.TryParse<Gender>(gender, true, out var parsedGender))
            {
                return BadRequestError("invalid_gender", "Filter gender tidak dikenali.");
            }

            query = query.Where(u => u.Profile!.Gender == parsedGender);
        }

        var total = await query.CountAsync(ct);

        // Ordering happens in the database, before paging — previously boosted partners
        // beyond the first 100 rows were never shown.
        var partners = await query
            .OrderByDescending(u => db.BoostActivations.Any(b => b.PartnerId == u.Id && b.ExpiresAt > now))
            .ThenByDescending(u => u.CreatedAt)
            .Skip(skip)
            .Take(take)
            .Include(u => u.Profile)
            .Include(u => u.PartnerProfile)!.ThenInclude(p => p!.PartnerCategories).ThenInclude(pc => pc.Category)
            .ToListAsync(ct);
        var partnerIds = partners.Select(p => p.Id).ToList();

        var ratings = await db.Reviews.AsNoTracking()
            .Where(r => partnerIds.Contains(r.TargetId))
            .GroupBy(r => r.TargetId)
            .Select(g => new { PartnerId = g.Key, Avg = g.Average(x => x.Rating), Count = g.Count() })
            .ToDictionaryAsync(x => x.PartnerId, ct);

        var boostedIds = (await db.BoostActivations.AsNoTracking()
                .Where(b => partnerIds.Contains(b.PartnerId) && b.ExpiresAt > now)
                .Select(b => b.PartnerId)
                .Distinct()
                .ToListAsync(ct))
            .ToHashSet();
        var pendampingProIds = (await db.Subscriptions.AsNoTracking()
                .Where(s => partnerIds.Contains(s.UserId)
                            && s.Tier == SubscriptionTier.PendampingPro
                            && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Cancelled)
                            && s.CurrentPeriodEnd > now)
                .Select(s => s.UserId)
                .Distinct()
                .ToListAsync(ct))
            .ToHashSet();

        var result = partners.Select(u =>
        {
            ratings.TryGetValue(u.Id, out var r);
            var profile = u.Profile!;
            var partnerProfile = u.PartnerProfile!;
            return new PartnerSummaryDto(
                u.Id,
                profile.FullName,
                profile.City,
                profile.PhotoUrl,
                partnerProfile.Bio,
                DtoMapper.ReadServices(partnerProfile.ServicesJson),
                partnerProfile.ServiceDescription,
                partnerProfile.VerificationStatus == VerificationStatus.Approved,
                partnerProfile.PartnerCategories.Select(c => c.Category.Name).ToList(),
                r?.Avg ?? 0,
                r?.Count ?? 0,
                boostedIds.Contains(u.Id),
                pendampingProIds.Contains(u.Id),
                AvailabilityRules.ApiName(AvailabilityRules.AcceptsRequests(partnerProfile.AvailabilityStatus, partnerProfile.PausedUntil, now) ? 0 : partnerProfile.AvailabilityStatus));
        }).ToList();

        SetTotalCount(total);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Search)]
    [AllowAnonymous]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var u = await db.Users.AsNoTracking()
            .Include(x => x.Profile)
            .Include(x => x.PartnerProfile)!.ThenInclude(p => p!.PartnerCategories).ThenInclude(pc => pc.Category)
            .FirstOrDefaultAsync(x => x.Id == id && x.Role == UserRole.Partner && x.Status == UserStatus.Active, ct);
        if (u?.Profile is null || u.PartnerProfile?.VerificationStatus != VerificationStatus.Approved)
        {
            return NotFoundError("partner_not_found", "Profil pendamping tidak ditemukan.");
        }

        var viewerId = CurrentUserId;
        if (viewerId is not null && viewerId != id && await db.IsBlockedBetweenAsync(viewerId.Value, id, ct))
        {
            return NotFoundError("partner_not_found", "Profil pendamping tidak ditemukan.");
        }

        var partnerProfile = u.PartnerProfile;
        var reviews = await db.Reviews.AsNoTracking()
            .Where(r => r.TargetId == id)
            .OrderByDescending(r => r.CreatedAt)
            .Take(20)
            .ToListAsync(ct);

        var now = DateTime.UtcNow;
        var pendampingPro = await db.Subscriptions.AsNoTracking().AnyAsync(s =>
            s.UserId == id
            && s.Tier == SubscriptionTier.PendampingPro
            && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Cancelled)
            && s.CurrentPeriodEnd > now, ct);

        await RecordProfileViewAsync(id, now, ct);

        var categoryOptions = partnerProfile.PartnerCategories
            .Where(pc => pc.Category.IsActive)
            .Select(pc => new CategoryDto(pc.CategoryId, pc.Category.Name))
            .ToList();

        return Ok(new PartnerDetailResponse(
            new PartnerDetailDto(
                u.Id,
                u.Profile.ToPublicDto(),
                new PartnerPublicProfileDto(
                    partnerProfile.Bio,
                    DtoMapper.ReadServices(partnerProfile.ServicesJson),
                    partnerProfile.ServiceDescription,
                    partnerProfile.VerificationStatus,
                    categoryOptions.Select(c => c.Name).ToList(),
                    categoryOptions)),
            reviews.Select(r => r.ToDto()).ToList(),
            pendampingPro,
            AvailabilityRules.ApiName(AvailabilityRules.AcceptsRequests(partnerProfile.AvailabilityStatus, partnerProfile.PausedUntil, now) ? 0 : partnerProfile.AvailabilityStatus)));
    }

    /// <summary>
    /// Only logged-in viewers count, once per viewer per 24h. Anonymous GETs used to insert a row
    /// every time, so PendampingPro "views" were trivially inflatable and the table unbounded.
    /// </summary>
    private async Task RecordProfileViewAsync(Guid partnerId, DateTime now, CancellationToken ct)
    {
        var viewerId = CurrentUserId;
        if (viewerId is null || viewerId == partnerId) return;

        var since = now.AddHours(-24);
        var seen = await db.ProfileViews.AnyAsync(v => v.PartnerId == partnerId && v.ViewerId == viewerId && v.CreatedAt > since, ct);
        if (seen) return;

        db.ProfileViews.Add(new ProfileView { Id = Guid.NewGuid(), PartnerId = partnerId, ViewerId = viewerId, CreatedAt = now });
        await db.SaveChangesAsync(ct);
    }

    [HttpPost("apply")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    [Authorize]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> Apply([FromForm] PartnerApplyRequest req, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var uid = userId.Value;

        // Validate everything before touching the tracked entity.
        var services = (req.Services ?? Array.Empty<string>())
            .Select(x => x?.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (services.Length == 0)
        {
            return BadRequestError("services_required", "Tulis minimal satu layanan yang kamu sediakan.");
        }

        if (services.Length > MaxServices || services.Any(s => s.Length > MaxServiceLength))
        {
            return BadRequestError("services_invalid", $"Maksimal {MaxServices} layanan, masing-masing {MaxServiceLength} karakter.");
        }

        var serviceDescription = (req.ServiceDescription ?? "").Trim();
        if (string.IsNullOrWhiteSpace(serviceDescription))
        {
            return BadRequestError("service_description_required", "Ceritakan layanan yang kamu sediakan.");
        }

        var bio = (req.Bio ?? "").Trim();
        if (bio.Length == 0)
        {
            return BadRequestError("bio_required", "Bio wajib diisi.");
        }

        var categoryIds = (req.CategoryIds ?? Array.Empty<int>()).Distinct().ToArray();
        if (categoryIds.Length == 0)
        {
            return BadRequestError("categories_required", "Pilih minimal satu kategori.");
        }

        var validCategoryCount = await db.Categories.CountAsync(c => categoryIds.Contains(c.Id) && c.IsActive, ct);
        if (validCategoryCount != categoryIds.Length)
        {
            return BadRequestError("categories_invalid", "Ada kategori yang tidak dikenali.");
        }

        foreach (var file in new[] { req.Ktp, req.Selfie })
        {
            if (file is null) continue;
            if (file.Length == 0 || file.Length > MaxDocumentBytes)
            {
                return BadRequestError("invalid_file", "Dokumen maks 5MB.");
            }

            if (!AllowedDocumentTypes.Contains(file.ContentType))
            {
                return BadRequestError("invalid_file_type", "Dokumen harus JPEG, PNG, WebP, atau PDF.");
            }
        }

        var user = await db.Users.Include(u => u.PartnerProfile).FirstOrDefaultAsync(u => u.Id == uid, ct);
        if (user is null) return NotFoundError("user_not_found", "Akun tidak ditemukan.");
        if (user.Role == UserRole.Admin)
        {
            return ConflictError("admin_cannot_be_partner", "Akun admin tidak bisa jadi pendamping.");
        }

        // The role claim in the current JWT is refreshed per request from the DB
        // (see OnTokenValidated in Program.cs), so no re-login is needed.
        user.Role = UserRole.Partner;
        user.PartnerProfile ??= new PartnerProfile { UserId = uid };
        user.PartnerProfile.Bio = bio;
        user.PartnerProfile.ServicesJson = DtoMapper.WriteServices(services);
        user.PartnerProfile.ServiceDescription = serviceDescription;
        // Harga tidak ditentukan di profil. Customer dan pendamping menyepakati detail
        // lewat chat; pendamping mengisi nominal saat menerima booking.
        if (req.Ktp is not null)
        {
            await using var ktp = req.Ktp.OpenReadStream();
            user.PartnerProfile.KtpFileRef = await documents.SaveEncryptedAsync(ktp, req.Ktp.FileName, ct);
        }

        if (req.Selfie is not null)
        {
            await using var selfie = req.Selfie.OpenReadStream();
            user.PartnerProfile.SelfieFileRef = await documents.SaveEncryptedAsync(selfie, req.Selfie.FileName, ct);
        }

        // Product decision (MVP): onboarding is immediate; admin can still reject later.
        user.PartnerProfile.VerificationStatus = VerificationStatus.Approved;
        user.PartnerProfile.VerifiedAt ??= DateTime.UtcNow;
        user.PartnerProfile.RejectionReason = null;

        var existing = await db.PartnerCategories.Where(pc => pc.PartnerId == uid).ToListAsync(ct);
        db.PartnerCategories.RemoveRange(existing);
        foreach (var catId in categoryIds)
        {
            db.PartnerCategories.Add(new PartnerCategory { PartnerId = uid, CategoryId = catId });
        }

        await db.SaveChangesAsync(ct);
        await notify.NotifyAsync(uid, NotificationType.System, "Profil pendamping aktif", "Profil kamu sudah aktif dan bisa menerima chat.", ct);
        await audit.LogAsync(uid, "partner_apply", "partner_profile", uid.ToString(), null, ct);
        return Ok(new { status = "active" });
    }
}
