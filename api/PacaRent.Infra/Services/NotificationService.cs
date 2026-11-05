using Microsoft.EntityFrameworkCore;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Infra.Data;

namespace PacaRent.Infra.Services;

public interface INotificationService
{
    Task NotifyAsync(Guid userId, NotificationType type, string title, string body, CancellationToken ct = default);
    Task<IReadOnlyList<Notification>> GetUnreadAsync(Guid userId, CancellationToken ct = default);
    /// <returns>False kalau notifikasi tidak ada / bukan milik user.</returns>
    Task<bool> MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default);
}

public class NotificationService(PacaRentDbContext db, IEmailQueue emailQueue) : INotificationService
{
    public async Task NotifyAsync(Guid userId, NotificationType type, string title, string body, CancellationToken ct = default)
    {
        db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type,
            Title = title,
            Body = body
        });
        await db.SaveChangesAsync(ct);

        var email = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId && u.Status == UserStatus.Active)
            .Select(u => u.Email)
            .FirstOrDefaultAsync(ct);
        if (!string.IsNullOrWhiteSpace(email))
        {
            emailQueue.Enqueue(new EmailMessage(email, title, body));
        }
    }

    public async Task<IReadOnlyList<Notification>> GetUnreadAsync(Guid userId, CancellationToken ct = default) =>
        await db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId && !n.IsRead)
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .ToListAsync(ct);

    public async Task<bool> MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default)
    {
        var n = await db.Notifications.FirstOrDefaultAsync(x => x.Id == notificationId && x.UserId == userId, ct);
        if (n is null) return false;
        if (!n.IsRead)
        {
            n.IsRead = true;
            await db.SaveChangesAsync(ct);
        }

        return true;
    }
}
