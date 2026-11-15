using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PacaRent.Api.Extensions;
using PacaRent.Api.Models;
using PacaRent.Core.Enums;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Controllers;

[Route("api/v1/profile")]
[Authorize]
public class ProfileController(PacaRentDbContext db, IAuditService audit, IWebHostEnvironment env) : ApiControllerBase
{
    private const long MaxPhotoBytes = 5 * 1024 * 1024;

    [HttpPut]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Update([FromBody] UpdateProfileRequest req, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        if (!BusinessRules.IsAdult(req.BirthDate))
        {
            return BadRequestError("underage", "Usia minimal 18 tahun.");
        }

        if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.City))
        {
            return BadRequestError("profile_required", "Nama dan kota wajib diisi.");
        }

        var profile = await db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);
        if (profile is null) return NotFoundError("profile_not_found", "Profil tidak ditemukan.");
        profile.FullName = req.FullName.Trim();
        profile.City = req.City.Trim();
        // PhotoUrl is intentionally NOT taken from the client — it used to accept any URL,
        // which then got rendered on other users' screens. Only POST /profile/photo sets it.
        profile.EmergencyContactName = string.IsNullOrWhiteSpace(req.EmergencyContactName) ? null : req.EmergencyContactName.Trim();
        profile.EmergencyContactPhone = string.IsNullOrWhiteSpace(req.EmergencyContactPhone) ? null : req.EmergencyContactPhone.Trim();
        profile.BirthDate = req.BirthDate;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(userId, "update_profile", "user_profile", userId.ToString(), null, ct);
        return Ok(profile.ToMeDto());
    }

    [HttpPost("photo")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    [RequestSizeLimit(MaxPhotoBytes + 64 * 1024)]
    public async Task<IActionResult> UploadPhoto(IFormFile file, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        if (file.Length == 0 || file.Length > MaxPhotoBytes)
        {
            return BadRequestError("invalid_file", "Foto maks 5MB.");
        }

        await using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();

        // Trust the bytes, not the client-supplied Content-Type.
        var detectedType = DetectImageType(bytes);
        if (detectedType is null)
        {
            return BadRequestError("invalid_file_type", "Format foto harus JPEG, PNG, atau WebP.");
        }

        var profile = await db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);
        if (profile is null) return NotFoundError("profile_not_found", "Profil tidak ditemukan.");

        profile.PhotoBlob = bytes;
        profile.PhotoContentType = detectedType;
        profile.PhotoUrl = $"{ApiVersioning.Prefix}/profile/{userId}/photo";
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(userId, "upload_profile_photo", "user_profile", userId.ToString(), null, ct);
        return Ok(new { photoUrl = profile.PhotoUrl });
    }

    [HttpGet("{userId:guid}/photo")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPhoto(Guid userId, CancellationToken ct)
    {
        var profile = await db.UserProfiles.AsNoTracking()
            .Where(p => p.UserId == userId && p.User.Status == UserStatus.Active)
            .Select(p => new { p.PhotoBlob, p.PhotoContentType })
            .FirstOrDefaultAsync(ct);
        if (profile?.PhotoBlob is null) return NotFoundError("photo_not_found", "Foto tidak ditemukan.");

        Response.Headers.CacheControl = "public, max-age=300";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(profile.PhotoBlob, profile.PhotoContentType ?? "application/octet-stream");
    }

    /// <summary>Personal data export (UU PDP). No password hash, no document refs.</summary>
    [HttpGet("export")]
    [EnableRateLimiting(RateLimitPolicies.Sensitive)]
    public async Task<IActionResult> ExportData(CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var user = await db.Users.AsNoTracking()
            .Include(u => u.Profile)
            .Include(u => u.PartnerProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return NotFoundError("user_not_found", "Akun tidak ditemukan.");

        var bookings = await db.Bookings.AsNoTracking()
            .Include(b => b.Category).Include(b => b.Payment)
            .Where(b => b.UserId == userId || b.PartnerId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(ct);
        var subscriptions = await db.Subscriptions.AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(ct);
        var reviews = await db.Reviews.AsNoTracking()
            .Where(r => r.ReviewerId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        var pp = user.PartnerProfile;
        return Ok(new DataExportDto(
            user.ToMeResponse(),
            user.CreatedAt,
            pp is null
                ? null
                : new PartnerProfileExportDto(pp.VerificationStatus, pp.Bio, DtoMapper.ReadServices(pp.ServicesJson),
                    pp.ServiceDescription, pp.KtpFileRef is not null, pp.SelfieFileRef is not null),
            bookings.Select(b => b.ToDto()).ToList(),
            subscriptions.Select(s => s.ToDto()).ToList(),
            reviews.Select(r => r.ToDto()).ToList()));
    }

    /// <summary>
    /// Deactivates the account and scrubs personal data. Sessions are revoked immediately and
    /// open bookings are closed (held payments refunded).
    /// </summary>
    [HttpDelete]
    [EnableRateLimiting(RateLimitPolicies.Sensitive)]
    public async Task<IActionResult> RequestDeletion(CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var user = await db.Users.Include(u => u.Profile).Include(u => u.PartnerProfile).FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return NotFoundError("user_not_found", "Akun tidak ditemukan.");
        if (user.Role == UserRole.Admin)
        {
            return ConflictError("admin_cannot_self_delete", "Akun admin tidak bisa dihapus dari sini.");
        }

        var now = DateTime.UtcNow;
        user.Status = UserStatus.Blocked;
        user.Email = $"deleted-{userId}@pacarent.local";
        user.Phone = null;
        if (user.Profile is not null)
        {
            user.Profile.FullName = "Akun dihapus";
            user.Profile.PhotoBlob = null;
            user.Profile.PhotoContentType = null;
            user.Profile.PhotoUrl = null;
            user.Profile.EmergencyContactName = null;
            user.Profile.EmergencyContactPhone = null;
        }

        if (user.PartnerProfile is not null)
        {
            user.PartnerProfile.Bio = "";
            user.PartnerProfile.ServiceDescription = "";
            user.PartnerProfile.ServicesJson = "[]";
        }

        await db.RevokeAllRefreshTokensAsync(user.Id, now, ct);
        var closed = await db.CloseOpenBookingsForUserAsync(user.Id, ct);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(userId, "data_deletion_request", "user", userId.ToString(), new { closedBookings = closed.Count }, ct);
        AuthSessionCookies.Clear(Response, env);
        return Ok(new { message = "Permintaan penghapusan dicatat; akun dinonaktifkan." });
    }

    private static string? DetectImageType(ReadOnlySpan<byte> b)
    {
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        if (b.Length >= 8 && b[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return "image/png";
        if (b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8)) return "image/webp";
        return null;
    }
}
