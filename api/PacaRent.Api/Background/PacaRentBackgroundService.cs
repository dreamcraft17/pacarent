using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PacaRent.Core.Enums;
using PacaRent.Core.Options;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Background;

/// <summary>
/// Minute-tick housekeeping. Each step is its own query + save, so one failing step
/// doesn't block the others. Single-instance assumption: run one API process (systemd unit),
/// or move this to a dedicated worker before scaling out.
/// </summary>
public class PacaRentBackgroundService(IServiceProvider services, ILogger<PacaRentBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            await RunStepAsync("expire_pending_bookings", ExpirePendingBookingsAsync, stoppingToken);
            await RunStepAsync("expire_unpaid_bookings", ExpireUnpaidBookingsAsync, stoppingToken);
            await RunStepAsync("start_services", StartServicesAsync, stoppingToken);
            await RunStepAsync("release_payments", ReleasePaymentsAsync, stoppingToken);
            await RunStepAsync("expire_subscriptions", ExpireSubscriptionsAsync, stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunStepAsync(string name, Func<IServiceProvider, DateTime, CancellationToken, Task> step, CancellationToken ct)
    {
        try
        {
            await using var scope = services.CreateAsyncScope();
            await step(scope.ServiceProvider, DateTime.UtcNow, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // shutting down
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Background step {Step} failed", name);
        }
    }

    /// <summary>Partner didn't answer within the response window.</summary>
    private static async Task ExpirePendingBookingsAsync(IServiceProvider sp, DateTime now, CancellationToken ct)
    {
        var db = sp.GetRequiredService<PacaRentDbContext>();
        var expired = await db.Bookings
            .Where(b => b.Status == BookingStatus.PendingPartner && b.PartnerRespondBy != null && b.PartnerRespondBy < now)
            .ToListAsync(ct);
        if (expired.Count == 0) return;

        foreach (var b in expired) b.Status = BookingStatus.Expired;
        await db.SaveChangesAsync(ct);

        var notify = sp.GetRequiredService<INotificationService>();
        var audit = sp.GetRequiredService<IAuditService>();
        foreach (var b in expired)
        {
            await notify.NotifyAsync(b.UserId, NotificationType.Booking, "Janji temu kedaluwarsa", "Talent belum menjawab sampai batas waktu, jadi request otomatis kedaluwarsa.", ct);
            await notify.NotifyAsync(b.PartnerId, NotificationType.Booking, "Janji temu kedaluwarsa", "Request kedaluwarsa karena belum dijawab.", ct);
            await audit.LogAsync(null, "expire_appointment", "booking", b.Id.ToString(), new { reason = "partner_no_response" }, ct);
        }
    }

    /// <summary>Accepted but never paid by the scheduled time (only when payments are on).</summary>
    private static async Task ExpireUnpaidBookingsAsync(IServiceProvider sp, DateTime now, CancellationToken ct)
    {
        // Alur pembayaran booking sudah dimatikan (PacaRent bukan perantara pembayaran).
        if (!sp.GetRequiredService<IOptionsMonitor<PacaRentSettings>>().CurrentValue.LegacyBookingPaymentsEnabled) return;

        var db = sp.GetRequiredService<PacaRentDbContext>();
        var expired = await db.Bookings
            .Where(b => b.Status == BookingStatus.Accepted && b.ScheduledAt <= now)
            .ToListAsync(ct);
        if (expired.Count == 0) return;

        foreach (var b in expired) b.Status = BookingStatus.Cancelled;
        await db.SaveChangesAsync(ct);

        var notify = sp.GetRequiredService<INotificationService>();
        var audit = sp.GetRequiredService<IAuditService>();
        foreach (var b in expired)
        {
            await notify.NotifyAsync(b.UserId, NotificationType.Booking, "Booking dibatalkan", "Booking belum dibayar sampai jadwal tiba.", ct);
            await notify.NotifyAsync(b.PartnerId, NotificationType.Booking, "Booking dibatalkan", "Customer belum membayar sampai jadwal tiba.", ct);
            await audit.LogAsync(null, "auto_cancel", "booking", b.Id.ToString(), new { reason = "unpaid" }, ct);
        }
    }

    private static async Task StartServicesAsync(IServiceProvider sp, DateTime now, CancellationToken ct)
    {
        var db = sp.GetRequiredService<PacaRentDbContext>();
        var starting = await db.Bookings
            .Where(b => b.Status == BookingStatus.Paid && b.ScheduledAt <= now)
            .ToListAsync(ct);
        if (starting.Count == 0) return;

        foreach (var b in starting) b.Status = BookingStatus.InProgress;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Claim window passed without a dispute → pay the partner.</summary>
    private static async Task ReleasePaymentsAsync(IServiceProvider sp, DateTime now, CancellationToken ct)
    {
        // Tidak ada pencairan dana otomatis: PacaRent tidak memegang uang pengguna.
        if (!sp.GetRequiredService<IOptionsMonitor<PacaRentSettings>>().CurrentValue.LegacyBookingPaymentsEnabled) return;

        var db = sp.GetRequiredService<PacaRentDbContext>();
        var toRelease = await db.Bookings
            .Include(b => b.Payment)
            .Where(b => b.Status == BookingStatus.Completed
                        && b.Payment != null
                        && b.Payment.Status == PaymentStatus.Held
                        && b.ClaimDeadline != null
                        && b.ClaimDeadline < now)
            .ToListAsync(ct);
        if (toRelease.Count == 0) return;

        foreach (var b in toRelease)
        {
            b.Payment!.Status = PaymentStatus.Released;
            b.Payment.ReleasedAt = now;
        }

        await db.SaveChangesAsync(ct);

        var notify = sp.GetRequiredService<INotificationService>();
        var audit = sp.GetRequiredService<IAuditService>();
        foreach (var b in toRelease)
        {
            await notify.NotifyAsync(b.PartnerId, NotificationType.Payment, "Dana dicairkan", "Pembayaran booking telah dicairkan ke kamu.", ct);
            await audit.LogAsync(null, "release_payment", "payment", b.Payment!.Id.ToString(), null, ct);
        }
    }

    /// <summary>Periods that ended → Expired; checkouts never paid → Expired.</summary>
    private static async Task ExpireSubscriptionsAsync(IServiceProvider sp, DateTime now, CancellationToken ct)
    {
        var db = sp.GetRequiredService<PacaRentDbContext>();
        var staleCheckout = now.AddHours(-BusinessRules.PendingSubscriptionTtlHours);
        var expired = await db.Subscriptions
            .Where(s => ((s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Cancelled) && s.CurrentPeriodEnd <= now)
                        || (s.Status == SubscriptionStatus.Pending && s.CreatedAt < staleCheckout))
            .ToListAsync(ct);
        if (expired.Count == 0) return;

        foreach (var s in expired) s.Status = SubscriptionStatus.Expired;
        await db.SaveChangesAsync(ct);
    }
}
