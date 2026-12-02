using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PacaRent.Api.Extensions;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Controllers;

/// <summary>Blokir pengguna. Dicek di backend: chat, janji temu, favorit, dan hasil pencarian.</summary>
[Route("api/v1/blocks")]
[Authorize]
public class BlocksController(PacaRentDbContext db, IAuditService audit) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var items = await db.UserBlocks.AsNoTracking().Where(b => b.BlockerId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new { userId = b.BlockedId, b.Blocked.Profile!.FullName, blockedAt = b.CreatedAt })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPut("{targetId:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Block(Guid targetId, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        if (targetId == userId) return BadRequestError("invalid_target", "Tidak bisa memblokir diri sendiri.");
        var target = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == targetId, ct);
        if (target is null) return NotFoundError("user_not_found", "Pengguna tidak ditemukan.");
        if (target.Role == UserRole.Admin) return BadRequestError("invalid_target", "Akun ini tidak bisa diblokir.");

        if (!await db.UserBlocks.AnyAsync(b => b.BlockerId == userId && b.BlockedId == targetId, ct))
        {
            db.UserBlocks.Add(new UserBlock { BlockerId = userId.Value, BlockedId = targetId });
            // Favorit dua arah dihapus supaya tidak muncul lagi.
            var favs = await db.FavoriteTalents.Where(f => (f.UserId == userId && f.PartnerId == targetId) || (f.UserId == targetId && f.PartnerId == userId)).ToListAsync(ct);
            db.FavoriteTalents.RemoveRange(favs);
            await db.SaveChangesAsync(ct);
            await audit.LogAsync(userId, "block_user", "user", targetId.ToString(), null, ct);
        }
        return NoContent();
    }

    [HttpDelete("{targetId:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Unblock(Guid targetId, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var row = await db.UserBlocks.FirstOrDefaultAsync(b => b.BlockerId == userId && b.BlockedId == targetId, ct);
        if (row is not null)
        {
            db.UserBlocks.Remove(row);
            await db.SaveChangesAsync(ct);
            await audit.LogAsync(userId, "unblock_user", "user", targetId.ToString(), null, ct);
        }
        return NoContent();
    }
}
