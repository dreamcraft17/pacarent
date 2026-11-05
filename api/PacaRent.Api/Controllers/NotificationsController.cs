using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PacaRent.Api.Models;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Controllers;

[Route("api/v1/notifications")]
[Authorize]
public class NotificationsController(INotificationService notifications) : ApiControllerBase
{
    /// <summary>Latest 50 unread notifications.</summary>
    [HttpGet]
    public async Task<IActionResult> Unread(CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var items = await notifications.GetUnreadAsync(userId.Value, ct);
        return Ok(items.Select(n => n.ToDto()).ToList());
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        if (!await notifications.MarkReadAsync(userId.Value, id, ct))
        {
            return NotFoundError("notification_not_found", "Notifikasi tidak ditemukan.");
        }

        return Ok(new { read = true });
    }
}
