using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PacaRent.Api.Extensions;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Infra.Data;

namespace PacaRent.Api.Controllers;

[Route("api/v1/favorites")]
[Authorize]
public class FavoritesController(PacaRentDbContext db) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? limit, [FromQuery] int? offset, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var (take, skip) = Page(limit, offset);

        // Talent yang memblokir / diblokir tidak ikut tampil.
        var q = db.FavoriteTalents.AsNoTracking()
            .Where(f => f.UserId == userId && f.Partner.Status == UserStatus.Active
                && !db.UserBlocks.Any(b => (b.BlockerId == userId && b.BlockedId == f.PartnerId) || (b.BlockerId == f.PartnerId && b.BlockedId == userId)));
        SetTotalCount(await q.CountAsync(ct));
        var items = await q.OrderByDescending(f => f.CreatedAt).Skip(skip).Take(take)
            .Select(f => new { partnerId = f.PartnerId, f.Partner.Profile!.FullName, f.Partner.Profile.City, f.Partner.Profile.PhotoUrl, savedAt = f.CreatedAt })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("ids")]
    public async Task<IActionResult> Ids(CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        return Ok(await db.FavoriteTalents.AsNoTracking().Where(f => f.UserId == userId).Select(f => f.PartnerId).ToListAsync(ct));
    }

    [HttpPut("{partnerId:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Add(Guid partnerId, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        if (partnerId == userId) return BadRequestError("invalid_partner", "Tidak bisa menyimpan diri sendiri.");

        var ok = await db.Users.AsNoTracking().AnyAsync(u => u.Id == partnerId && u.Role == UserRole.Partner && u.Status == UserStatus.Active, ct);
        if (!ok) return NotFoundError("partner_not_found", "Talent tidak ditemukan.");
        if (await db.IsBlockedBetweenAsync(userId.Value, partnerId, ct)) return StatusCode(403, new Models.ApiError("blocked", "Talent ini tidak tersedia."));

        if (!await db.FavoriteTalents.AnyAsync(f => f.UserId == userId && f.PartnerId == partnerId, ct))
        {
            db.FavoriteTalents.Add(new FavoriteTalent { UserId = userId.Value, PartnerId = partnerId });
            await db.SaveChangesAsync(ct);
        }
        return NoContent(); // idempoten
    }

    [HttpDelete("{partnerId:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Remove(Guid partnerId, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var fav = await db.FavoriteTalents.FirstOrDefaultAsync(f => f.UserId == userId && f.PartnerId == partnerId, ct);
        if (fav is not null)
        {
            db.FavoriteTalents.Remove(fav);
            await db.SaveChangesAsync(ct);
        }
        return NoContent();
    }
}
