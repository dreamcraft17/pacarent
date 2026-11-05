using Microsoft.EntityFrameworkCore;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Extensions;

/// <summary>Queries/commands shared by several controllers and the background job.</summary>
public static class DbQueries
{
    /// <summary>
    /// The subscription that currently grants a tier (Active, or Cancelled but still inside the period).
    /// Pending checkouts never shadow an active plan — the old "latest non-expired row" lookup
    /// dropped a paying user to Free as soon as they opened a new checkout.
    /// </summary>
    public static Task<Subscription?> GetEntitledSubscriptionAsync(
        this PacaRentDbContext db, Guid userId, DateTime now, CancellationToken ct) =>
        db.Subscriptions
            .Where(s => s.UserId == userId
                        && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Cancelled)
                        && s.CurrentPeriodEnd > now)
            .OrderByDescending(s => s.CurrentPeriodEnd)
            .FirstOrDefaultAsync(ct);

    public static async Task RevokeAllRefreshTokensAsync(this PacaRentDbContext db, Guid userId, DateTime now, CancellationToken ct)
    {
        var tokens = await db.RefreshTokens.Where(r => r.UserId == userId && r.RevokedAt == null).ToListAsync(ct);
        foreach (var t in tokens) t.RevokedAt = now;
    }

    /// <summary>
    /// Closes every open booking a user is part of (used when blocking/deleting an account).
    /// Held money goes back to the customer. Disputed bookings are left for an admin.
    /// Caller saves.
    /// </summary>
    public static async Task<IReadOnlyList<Booking>> CloseOpenBookingsForUserAsync(
        this PacaRentDbContext db, Guid userId, CancellationToken ct)
    {
        var open = await db.Bookings
            .Include(b => b.Payment)
            .Where(b => (b.UserId == userId || b.PartnerId == userId)
                        && (b.Status == BookingStatus.PendingPartner
                            || b.Status == BookingStatus.Accepted
                            || b.Status == BookingStatus.Paid
                            || b.Status == BookingStatus.InProgress))
            .ToListAsync(ct);

        foreach (var b in open)
        {
            if (b.Payment?.Status == PaymentStatus.Held)
            {
                b.Payment.Status = PaymentStatus.Refunded;
                b.Status = BookingStatus.Refunded;
            }
            else
            {
                b.Status = BookingStatus.Cancelled;
            }
        }

        return open;
    }

    public static async Task NotifyAdminsAsync(
        this PacaRentDbContext db, INotificationService notify, NotificationType type, string title, string body, CancellationToken ct)
    {
        var admins = await db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Admin && u.Status == UserStatus.Active)
            .Select(u => u.Id)
            .ToListAsync(ct);
        foreach (var adminId in admins)
        {
            await notify.NotifyAsync(adminId, type, title, body, ct);
        }
    }
}
