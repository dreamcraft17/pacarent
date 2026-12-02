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

/// <summary>Galeri talent. Upload tervalidasi dari byte, metadata dibuang, tampil publik hanya setelah disetujui admin.</summary>
[Route("api/v1/gallery")]
public class GalleryController(PacaRentDbContext db, IAuditService audit, IOptionsMonitor<PacaRentSettings> settings) : ApiControllerBase
{
    public const int MaxPhotos = 8;

    private static string Url(Guid id) => $"{ApiVersioning.Prefix}/gallery/{id}/image";

    [HttpGet("me")]
    [Authorize(Roles = nameof(UserRole.Partner))]
    public async Task<IActionResult> Mine(CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var rows = await db.GalleryPhotos.AsNoTracking().Where(g => g.PartnerId == userId)
            .OrderBy(g => g.SortOrder).Select(g => new { g.Id, g.IsPrimary, g.ModerationStatus, g.ModerationNote, g.SortOrder }).ToListAsync(ct);
        return Ok(rows.Select(g => new { g.Id, url = Url(g.Id), g.IsPrimary, moderation = Mod(g.ModerationStatus), g.ModerationNote, g.SortOrder }));
    }

    /// <summary>Galeri publik: hanya foto Approved.</summary>
    [HttpGet("partner/{partnerId:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> Public(Guid partnerId, CancellationToken ct)
    {
        if (!settings.CurrentValue.GalleryEnabled) return Ok(Array.Empty<object>());
        var rows = await db.GalleryPhotos.AsNoTracking().Where(g => g.PartnerId == partnerId && g.ModerationStatus == 1)
            .OrderByDescending(g => g.IsPrimary).ThenBy(g => g.SortOrder).Select(g => g.Id).ToListAsync(ct);
        return Ok(rows.Select(id => new { id, url = Url(id) }));
    }

    [HttpGet("{id:guid}/image")]
    [AllowAnonymous]
    public async Task<IActionResult> Image(Guid id, CancellationToken ct)
    {
        var g = await db.GalleryPhotos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (g is null) return NotFound();
        if (g.ModerationStatus != 1)
        {
            // Belum disetujui: hanya pemilik atau admin yang boleh lihat.
            var uid = CurrentUserId;
            var isAdmin = User.IsInRole(nameof(UserRole.Admin));
            if (!isAdmin && uid != g.PartnerId) return NotFound();
        }
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = g.ModerationStatus == 1 ? "public, max-age=3600" : "private, no-store";
        return File(g.Data, g.ContentType);
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Partner))]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    [RequestSizeLimit(ImageSanitizer.MaxBytes + 64 * 1024)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        if (!settings.CurrentValue.GalleryEnabled) return StatusCode(403, new ApiError("gallery_disabled", "Galeri belum dibuka."));
        if (file is null || file.Length == 0 || file.Length > ImageSanitizer.MaxBytes) return BadRequestError("invalid_file", "Foto maks 5MB.");
        if (await db.GalleryPhotos.CountAsync(g => g.PartnerId == userId, ct) >= MaxPhotos)
        {
            return Conflict(new ApiError("gallery_full", $"Maksimal {MaxPhotos} foto."));
        }

        await using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        var type = ImageSanitizer.Detect(bytes);
        if (type is null) return BadRequestError("invalid_file_type", "Format foto harus JPEG, PNG, atau WebP.");
        var clean = ImageSanitizer.Strip(bytes, type);
        if (clean is null) return BadRequestError("invalid_file", "File foto rusak.");

        var max = await db.GalleryPhotos.Where(g => g.PartnerId == userId).Select(g => (int?)g.SortOrder).MaxAsync(ct) ?? -1;
        var photo = new GalleryPhoto
        {
            Id = Guid.NewGuid(),
            PartnerId = userId.Value,
            Data = clean,
            ContentType = type,
            SizeBytes = clean.LongLength,
            SortOrder = max + 1,
            IsPrimary = !await db.GalleryPhotos.AnyAsync(g => g.PartnerId == userId, ct),
            ModerationStatus = 0,
        };
        db.GalleryPhotos.Add(photo);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(userId, "upload_gallery_photo", "gallery_photo", photo.Id.ToString(), new { photo.SizeBytes, type }, ct);
        return Created(Url(photo.Id), new { photo.Id, url = Url(photo.Id), moderation = "pending", photo.IsPrimary });
    }

    [HttpPut("{id:guid}/primary")]
    [Authorize(Roles = nameof(UserRole.Partner))]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> SetPrimary(Guid id, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var all = await db.GalleryPhotos.Where(g => g.PartnerId == userId).ToListAsync(ct);
        var target = all.FirstOrDefault(g => g.Id == id);
        if (target is null) return NotFoundError("photo_not_found", "Foto tidak ditemukan.");
        foreach (var g in all) g.IsPrimary = g.Id == id;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    public record ReorderRequest(List<Guid> Ids);

    [HttpPut("order")]
    [Authorize(Roles = nameof(UserRole.Partner))]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Reorder([FromBody] ReorderRequest req, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var all = await db.GalleryPhotos.Where(g => g.PartnerId == userId).ToListAsync(ct);
        var ids = req.Ids ?? new();
        if (ids.Count != all.Count || ids.Distinct().Count() != ids.Count || ids.Any(i => all.All(g => g.Id != i)))
        {
            return BadRequestError("invalid_order", "Urutan harus memuat semua foto kamu tepat satu kali.");
        }
        for (var i = 0; i < ids.Count; i++) all.First(g => g.Id == ids[i]).SortOrder = i;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Partner))]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Remove(Guid id, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var g = await db.GalleryPhotos.FirstOrDefaultAsync(x => x.Id == id && x.PartnerId == userId, ct);
        if (g is null) return NotFoundError("photo_not_found", "Foto tidak ditemukan.");
        db.GalleryPhotos.Remove(g);
        await db.SaveChangesAsync(ct);
        if (g.IsPrimary)
        {
            var next = await db.GalleryPhotos.Where(x => x.PartnerId == userId).OrderBy(x => x.SortOrder).FirstOrDefaultAsync(ct);
            if (next is not null) { next.IsPrimary = true; await db.SaveChangesAsync(ct); }
        }
        await audit.LogAsync(userId, "remove_gallery_photo", "gallery_photo", id.ToString(), null, ct);
        return NoContent();
    }

    // --- Moderasi admin ---

    [HttpGet("moderation")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> Pending(CancellationToken ct)
    {
        var rows = await db.GalleryPhotos.AsNoTracking().Where(g => g.ModerationStatus == 0)
            .OrderBy(g => g.CreatedAt).Take(100).Select(g => new { g.Id, g.PartnerId, g.CreatedAt }).ToListAsync(ct);
        return Ok(rows.Select(g => new { g.Id, g.PartnerId, g.CreatedAt, url = Url(g.Id) }));
    }

    public record ModerateRequest(bool Approve, string? Note);

    [HttpPost("{id:guid}/moderate")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<IActionResult> Moderate(Guid id, [FromBody] ModerateRequest req, CancellationToken ct)
    {
        var g = await db.GalleryPhotos.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (g is null) return NotFoundError("photo_not_found", "Foto tidak ditemukan.");
        if (!req.Approve && string.IsNullOrWhiteSpace(req.Note)) return BadRequestError("note_required", "Alasan penolakan wajib diisi.");
        g.ModerationStatus = req.Approve ? 1 : 2;
        g.ModerationNote = req.Approve ? null : req.Note!.Trim();
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(CurrentUserId, req.Approve ? "approve_gallery_photo" : "reject_gallery_photo", "gallery_photo", id.ToString(), new { g.PartnerId }, ct);
        return Ok(new { g.Id, moderation = Mod(g.ModerationStatus) });
    }

    private static string Mod(int s) => s switch { 1 => "approved", 2 => "rejected", _ => "pending" };
}
