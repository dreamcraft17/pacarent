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

namespace PacaRent.Api.Controllers;

/// <summary>Membership langganan (Plus/Pro untuk customer, PendampingPro untuk mitra) + boost consumable.
/// Harga masih TBD — lihat docs/MONETIZATION-SUBSCRIPTION.md. Pembayaran berulang memakai pola mock
/// yang sama dengan booking (Doku__UseSandboxMock) karena belum ada integrasi recurring billing asli.</summary>
[Route("api/v1/subscriptions")]
public class SubscriptionsController(
    PacaRentDbContext db,
    IOptions<DokuSettings> dokuOptions,
    IOptionsMonitor<PacaRentSettings> pacaSettings) : ApiControllerBase
{
    private decimal Price(SubscriptionTier t) =>
        pacaSettings.CurrentValue.PlanPricesIdr.TryGetValue(t.ToString(), out var v) ? v : 0m;

    private bool MembershipOpen =>
        !pacaSettings.CurrentValue.EarlyAccessEnabled && pacaSettings.CurrentValue.MembershipCheckoutEnabled;

    private bool BoostOpen =>
        !pacaSettings.CurrentValue.EarlyAccessEnabled && pacaSettings.CurrentValue.BoostCheckoutEnabled;

    private IActionResult Disabled(string what) => StatusCode(StatusCodes.Status403Forbidden, new ApiError(
        "checkout_disabled", $"{what} belum dibuka. PacaRent masih Early Access."));

    [HttpGet("plans")]
    [AllowAnonymous]
    public IActionResult Plans() => Ok(new[]
    {
        new SubscriptionPlanDto(
            SubscriptionTier.Free.ToString(),
            "Gratis",
            "Coba dulu — fitur dasar",
            [$"Jelajahi profil", $"Maksimal {BusinessRules.FreeTierActiveBookingCap} janji temu aktif", "Filter kota & kategori"],
            0m,
            "Selamanya gratis",
            "Customer"),
        new SubscriptionPlanDto(
            SubscriptionTier.Plus.ToString(),
            "Plus",
            "Minus one fix, tanpa batas",
            ["Janji temu aktif unlimited", "Semua fitur Gratis", "Badge Plus"],
            Price(SubscriptionTier.Plus),
            "Harga diumumkan saat dibuka",
            "Customer"),
        new SubscriptionPlanDto(
            SubscriptionTier.Pro.ToString(),
            "Pro",
            "Request kamu lebih kelihatan",
            ["Semua fitur Plus", "Prioritas di daftar request", "Notifikasi diprioritaskan ke talent"],
            Price(SubscriptionTier.Pro),
            "Harga diumumkan saat dibuka",
            "Customer"),
        new SubscriptionPlanDto(
            SubscriptionTier.PendampingPro.ToString(),
            "Pendamping Pro",
            "Profil lebih sering muncul",
            ["Boost listing 24 jam (1×/bulan)", "Stats agregat (jumlah view profil)"],
            Price(SubscriptionTier.PendampingPro),
            "Harga diumumkan saat dibuka",
            "Partner"),
    });

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();

        var now = DateTime.UtcNow;
        var subscription = await db.GetEntitledSubscriptionAsync(userId.Value, now, ct);
        var tier = BusinessRules.EffectiveTier(subscription, now);
        var activeCount = await db.Bookings.CountAsync(
            b => b.UserId == userId && BusinessRules.ActiveBookingStatuses.Contains(b.Status), ct);

        return Ok(new SubscriptionMeResponse(
            tier.ToString(),
            subscription?.Status.ToString() ?? SubscriptionStatus.Expired.ToString(),
            subscription?.CurrentPeriodEnd,
            subscription?.BoostUsedThisPeriod ?? false,
            activeCount,
            BusinessRules.GetActiveBookingCap(tier)));
    }

    [HttpPost("checkout")]
    [EnableRateLimiting(RateLimitPolicies.Payment)]
    [Authorize]
    public async Task<IActionResult> Checkout([FromBody] SubscribeRequest req, CancellationToken ct)
    {
        if (!MembershipOpen) return Disabled("Checkout membership");
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        if (!Enum.TryParse<SubscriptionTier>(req.Tier, true, out var tier) || tier == SubscriptionTier.Free)
        {
            return BadRequestError("invalid_tier", "Paket tidak dikenali.");
        }

        // Role from the DB, not the token — it can change (partner apply) mid-session.
        var role = await db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.Role).FirstAsync(ct);
        if (tier == SubscriptionTier.PendampingPro && role != UserRole.Partner)
        {
            return ForbiddenError("Pendamping Pro hanya untuk mitra.");
        }

        if (tier is SubscriptionTier.Plus or SubscriptionTier.Pro && role == UserRole.Partner)
        {
            return ForbiddenError("Plus/Pro untuk customer — mitra pakai Pendamping Pro.");
        }

        if (!dokuOptions.Value.UseSandboxMock)
        {
            return StatusCode(StatusCodes.Status501NotImplemented, new ApiError(
                "subscription_billing_not_configured",
                "Pembayaran langganan berulang belum tersedia di luar mode sandbox."));
        }

        var now = DateTime.UtcNow;
        var entitled = await db.GetEntitledSubscriptionAsync(userId.Value, now, ct);
        if (entitled is not null && entitled.Tier == tier && entitled.Status == SubscriptionStatus.Active)
        {
            return ConflictError("already_subscribed", "Kamu sudah berlangganan paket ini.");
        }

        // One open checkout per user: reuse it for the same tier, expire it for a different one.
        var pending = await db.Subscriptions
            .Where(s => s.UserId == userId && s.Status == SubscriptionStatus.Pending)
            .ToListAsync(ct);
        var reusable = pending.FirstOrDefault(s => s.Tier == tier && s.CreatedAt > now.AddHours(-BusinessRules.PendingSubscriptionTtlHours));
        foreach (var stale in pending.Where(s => s != reusable))
        {
            stale.Status = SubscriptionStatus.Expired;
        }

        var subscription = reusable ?? new Subscription
        {
            Id = Guid.NewGuid(),
            UserId = userId.Value,
            Tier = tier,
            Status = SubscriptionStatus.Pending,
            StartedAt = now,
            CurrentPeriodEnd = now.AddDays(BusinessRules.SubscriptionPeriodDays),
        };
        if (reusable is null)
        {
            db.Subscriptions.Add(subscription);
        }

        await db.SaveChangesAsync(ct);

        return Ok(new
        {
            subscriptionId = subscription.Id,
            tier = tier.ToString(),
            priceIdr = Price(tier),
            useMock = dokuOptions.Value.UseSandboxMock,
        });
    }

    /// <summary>Simulate successful subscription payment in sandbox (development only).
    /// Activating a plan supersedes any other plan the user currently has (upgrade/downgrade).</summary>
    [HttpPost("mock/complete/{subscriptionId:guid}")]
    [EnableRateLimiting(RateLimitPolicies.Payment)]
    [Authorize]
    public async Task<IActionResult> MockComplete(Guid subscriptionId, CancellationToken ct)
    {
        if (!MembershipOpen) return Disabled("Checkout membership");
        if (!dokuOptions.Value.UseSandboxMock)
        {
            return NotFoundError("mock_disabled", "Mock payment hanya saat Doku__UseSandboxMock=true.");
        }

        var userId = CurrentUserId;
        var subscription = await db.Subscriptions.FirstOrDefaultAsync(s => s.Id == subscriptionId, ct);
        if (subscription is null) return NotFoundError("subscription_not_found", "Langganan tidak ditemukan.");
        if (subscription.UserId != userId) return ForbiddenError();

        if (subscription.Status == SubscriptionStatus.Active)
        {
            return Ok(subscription.ToDto());
        }

        if (subscription.Status != SubscriptionStatus.Pending)
        {
            return ConflictError("checkout_expired", "Checkout sudah kedaluwarsa. Mulai checkout baru.");
        }

        var now = DateTime.UtcNow;
        var others = await db.Subscriptions
            .Where(s => s.UserId == userId && s.Id != subscriptionId
                        && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Cancelled))
            .ToListAsync(ct);
        foreach (var other in others)
        {
            other.Status = SubscriptionStatus.Expired;
        }

        // The paid period starts when payment succeeds, not when checkout was opened.
        subscription.Status = SubscriptionStatus.Active;
        subscription.StartedAt = now;
        subscription.CurrentPeriodEnd = now.AddDays(BusinessRules.SubscriptionPeriodDays);
        subscription.GatewayRef = $"MOCK-{subscriptionId:N}";
        await db.SaveChangesAsync(ct);

        return Ok(subscription.ToDto());
    }

    [HttpPost("cancel")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    [Authorize]
    public async Task<IActionResult> Cancel(CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();

        var subscription = await db.GetEntitledSubscriptionAsync(userId.Value, DateTime.UtcNow, ct);
        if (subscription is null || subscription.Status != SubscriptionStatus.Active)
        {
            return ConflictError("no_active_subscription", "Tidak ada langganan aktif.");
        }

        subscription.Status = SubscriptionStatus.Cancelled;
        subscription.CancelledAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(subscription.ToDto());
    }

    [HttpPost("boost")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    [Authorize]
    public async Task<IActionResult> Boost(CancellationToken ct)
    {
        if (!BoostOpen) return Disabled("Boost profil");
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();

        var now = DateTime.UtcNow;
        var subscription = await db.GetEntitledSubscriptionAsync(userId.Value, now, ct);
        if (subscription is null || subscription.Tier != SubscriptionTier.PendampingPro)
        {
            return ForbiddenError("Boost hanya untuk mitra Pendamping Pro.");
        }

        if (subscription.BoostUsedThisPeriod)
        {
            return ConflictError("boost_already_used", "Jatah boost bulan ini sudah dipakai.");
        }

        var boost = new BoostActivation
        {
            Id = Guid.NewGuid(),
            PartnerId = userId.Value,
            ActivatedAt = now,
            ExpiresAt = now.AddHours(BusinessRules.BoostDurationHours),
        };
        db.BoostActivations.Add(boost);
        subscription.BoostUsedThisPeriod = true;
        await db.SaveChangesAsync(ct);
        return Ok(new { boost.ExpiresAt });
    }

    [HttpGet("stats")]
    [Authorize]
    public async Task<IActionResult> Stats(CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();

        var subscription = await db.GetEntitledSubscriptionAsync(userId.Value, DateTime.UtcNow, ct);
        if (subscription is null || subscription.Tier != SubscriptionTier.PendampingPro)
        {
            return ForbiddenError("Stats hanya untuk mitra Pendamping Pro.");
        }

        var profileViewCount = await db.ProfileViews.CountAsync(v => v.PartnerId == userId, ct);
        var bookingCount = await db.Bookings.CountAsync(b => b.PartnerId == userId, ct);
        return Ok(new { profileViewCount, bookingCount });
    }
}
