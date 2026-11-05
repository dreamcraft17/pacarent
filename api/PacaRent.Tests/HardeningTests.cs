using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using PacaRent.Api.Controllers;
using PacaRent.Api.Extensions;
using PacaRent.Api.Models;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Core.Options;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Tests;

/// <summary>Regression tests for the API review fixes (2026-11-05).</summary>
public class HardeningTests
{
    private static PacaRentDbContext NewDb() =>
        new(new DbContextOptionsBuilder<PacaRentDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static ControllerContext AsUser(Guid userId, UserRole role = UserRole.User) => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, role.ToString()),
            ], "test")),
        },
    };

    private static BookingsController Bookings(PacaRentDbContext db, Guid userId, bool skipPayment = true) =>
        new(db, new NoOpNotify(), new AuditService(db),
            new StaticOptionsMonitor<PacaRentSettings>(new PacaRentSettings { SkipBookingPayment = skipPayment }))
        {
            ControllerContext = AsUser(userId),
        };

    /// <summary>Customer + approved partner offering category 1.</summary>
    private static async Task<(Guid Customer, Guid Partner)> SeedPairAsync(PacaRentDbContext db)
    {
        var customer = Guid.NewGuid();
        var partner = Guid.NewGuid();
        db.Categories.Add(new Category { Id = 1, Name = "Teman jalan" });
        db.Users.AddRange(
            new User
            {
                Id = customer, Email = "c@example.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123"),
                Role = UserRole.User, Status = UserStatus.Active,
                Profile = new UserProfile { UserId = customer, FullName = "Cust", City = "Jakarta", BirthDate = new DateOnly(1995, 1, 1) },
            },
            new User
            {
                Id = partner, Email = "p@example.com", PasswordHash = "super-secret-hash", Role = UserRole.Partner, Status = UserStatus.Active,
                Profile = new UserProfile
                {
                    UserId = partner, FullName = "Mitra", City = "Jakarta", BirthDate = new DateOnly(1996, 2, 2),
                    EmergencyContactName = "Ibu", EmergencyContactPhone = "08123456789", PhotoBlob = [1, 2, 3],
                },
                PartnerProfile = new PartnerProfile
                {
                    UserId = partner, VerificationStatus = VerificationStatus.Approved, Bio = "hai", KtpFileRef = "secret-ktp-ref",
                    PartnerCategories = [new PartnerCategory { PartnerId = partner, CategoryId = 1 }],
                },
            });
        await db.SaveChangesAsync();
        return (customer, partner);
    }

    private static async Task<Booking> SeedBookingAsync(
        PacaRentDbContext db, Guid customer, Guid partner, BookingStatus status, DateTime scheduledAt, PaymentStatus? payment = null)
    {
        var booking = new Booking
        {
            Id = Guid.NewGuid(), UserId = customer, PartnerId = partner, CategoryId = 1, ScheduledAt = scheduledAt,
            DurationHours = 2, MeetingLocation = "Cafe Senayan", Status = status, TotalAmount = 100_000m,
        };
        if (payment is not null)
        {
            booking.Payment = new Payment { Id = Guid.NewGuid(), BookingId = booking.Id, Amount = 100_000m, Status = payment.Value };
        }

        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return booking;
    }

    // ── Response shapes never leak entity internals ─────────────────────────

    [Fact]
    public async Task Create_booking_returns_dto_without_partner_secrets()
    {
        await using var db = NewDb();
        var (customer, partner) = await SeedPairAsync(db);
        db.ChangeTracker.Clear();

        var result = await Bookings(db, customer).Create(new CreateBookingRequest(
            partner, 1, DateTime.UtcNow.AddDays(3), 2, "Cafe Senayan", null), CancellationToken.None);

        var created = Assert.IsType<CreatedResult>(result);
        Assert.IsType<BookingDto>(created.Value);
        var json = JsonSerializer.Serialize(created.Value);
        Assert.DoesNotContain("super-secret-hash", json);
        Assert.DoesNotContain("secret-ktp-ref", json);
        Assert.DoesNotContain("p@example.com", json);
    }

    [Fact]
    public async Task Public_partner_detail_has_no_private_profile_fields()
    {
        await using var db = NewDb();
        var (_, partner) = await SeedPairAsync(db);
        var controller = new PartnersController(db, new NoOpDocuments(), new NoOpNotify(), new AuditService(db))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };

        var result = await controller.Get(partner, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<PartnerDetailResponse>(ok.Value);
        Assert.Single(body.Partner.PartnerProfile.CategoryOptions);
        var json = JsonSerializer.Serialize(body);
        Assert.DoesNotContain("08123456789", json);
        Assert.DoesNotContain("BirthDate", json);
        Assert.DoesNotContain("PhotoBlob", json);
        Assert.DoesNotContain("super-secret-hash", json);
        Assert.Equal(0, await db.ProfileViews.CountAsync()); // anonymous views aren't recorded
    }

    // ── Booking state machine ──────────────────────────────────────────────

    [Fact]
    public async Task Cancel_completed_booking_with_held_funds_is_refused()
    {
        await using var db = NewDb();
        var (customer, partner) = await SeedPairAsync(db);
        var booking = await SeedBookingAsync(db, customer, partner, BookingStatus.Completed, DateTime.UtcNow.AddHours(-5), PaymentStatus.Held);

        var result = await Bookings(db, customer).Cancel(booking.Id, CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal("cannot_cancel", Assert.IsType<ApiError>(conflict.Value).Code);
        var reloaded = await db.Payments.AsNoTracking().SingleAsync();
        Assert.Equal(PaymentStatus.Held, reloaded.Status);
    }

    [Fact]
    public async Task Partner_cannot_reject_a_paid_booking()
    {
        await using var db = NewDb();
        var (customer, partner) = await SeedPairAsync(db);
        var booking = await SeedBookingAsync(db, customer, partner, BookingStatus.Paid, DateTime.UtcNow.AddDays(2), PaymentStatus.Held);

        var result = await Bookings(db, partner).Reject(booking.Id, CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task Partner_cannot_complete_before_the_booking_ends()
    {
        await using var db = NewDb();
        var (customer, partner) = await SeedPairAsync(db);
        var booking = await SeedBookingAsync(db, customer, partner, BookingStatus.Paid, DateTime.UtcNow.AddDays(2), PaymentStatus.Held);

        var result = await Bookings(db, partner).Complete(booking.Id, CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal("too_early", Assert.IsType<ApiError>(conflict.Value).Code);
    }

    [Theory]
    [InlineData(72, false, BookingStatus.Refunded, PaymentStatus.Refunded, 100)]
    [InlineData(30, false, BookingStatus.Refunded, PaymentStatus.Refunded, 75)]
    [InlineData(6, false, BookingStatus.Cancelled, PaymentStatus.Released, 0)]
    [InlineData(6, true, BookingStatus.Refunded, PaymentStatus.Refunded, 100)]
    public void Cancellation_outcome_follows_policy(
        double hoursBefore, bool byPartner, BookingStatus expectedBooking, PaymentStatus expectedPayment, int expectedPct)
    {
        var now = new DateTime(2026, 11, 5, 12, 0, 0, DateTimeKind.Utc);
        var booking = new Booking
        {
            Status = BookingStatus.Paid,
            ScheduledAt = now.AddHours(hoursBefore),
            Payment = new Payment { Status = PaymentStatus.Held },
        };

        var outcome = BusinessRules.DecideCancellation(booking, byPartner, now);

        Assert.NotNull(outcome);
        Assert.Equal(expectedBooking, outcome!.BookingStatus);
        Assert.Equal(expectedPayment, outcome.PaymentStatus);
        Assert.Equal(expectedPct, outcome.RefundPercent);
    }

    [Theory]
    [InlineData(BookingStatus.InProgress)]
    [InlineData(BookingStatus.Completed)]
    [InlineData(BookingStatus.Refunded)]
    [InlineData(BookingStatus.Disputed)]
    public void Started_or_final_bookings_cannot_be_cancelled(BookingStatus status)
    {
        var now = DateTime.UtcNow;
        var booking = new Booking { Status = status, ScheduledAt = now.AddDays(1) };
        Assert.Null(BusinessRules.DecideCancellation(booking, cancelledByPartner: false, now));
    }

    // ── Subscriptions ──────────────────────────────────────────────────────

    [Fact]
    public async Task Pending_checkout_does_not_shadow_an_active_plan()
    {
        await using var db = NewDb();
        var userId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        db.Subscriptions.AddRange(
            new Subscription { Id = Guid.NewGuid(), UserId = userId, Tier = SubscriptionTier.Plus, Status = SubscriptionStatus.Active,
                CurrentPeriodEnd = now.AddDays(20), CreatedAt = now.AddDays(-10) },
            new Subscription { Id = Guid.NewGuid(), UserId = userId, Tier = SubscriptionTier.Pro, Status = SubscriptionStatus.Pending,
                CurrentPeriodEnd = now.AddDays(30), CreatedAt = now });
        await db.SaveChangesAsync();

        var entitled = await db.GetEntitledSubscriptionAsync(userId, now, CancellationToken.None);

        Assert.Equal(SubscriptionTier.Plus, BusinessRules.EffectiveTier(entitled, now));
    }

    // ── Auth sessions ──────────────────────────────────────────────────────

    private static AuthController Auth(PacaRentDbContext db) =>
        new(db, new ThrowingOtp(), new TokenService(Options.Create(new JwtSettings())), new AuditService(db),
            Options.Create(new JwtSettings()), new StaticOptionsMonitor<PacaRentSettings>(new PacaRentSettings()), new DevEnv())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };

    private static AuthRegisterRequest NewUser() => new(
        "rotate@example.com", null, "password123", "Rotasi", new DateOnly(1999, 1, 1), "Jakarta", true);

    [Fact]
    public async Task Refresh_rotates_and_reuse_of_old_token_revokes_everything()
    {
        await using var db = NewDb();
        var auth = Auth(db);
        var first = Assert.IsType<TokenResponse>(Assert.IsType<OkObjectResult>(
            await auth.Register(NewUser(), CancellationToken.None)).Value);

        var second = Assert.IsType<TokenResponse>(Assert.IsType<OkObjectResult>(
            await Auth(db).Refresh(new AuthRefreshRequest(first.RefreshToken), CancellationToken.None)).Value);
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);

        // Replaying the rotated-out token = theft signal → whole family revoked.
        Assert.IsType<UnauthorizedObjectResult>(await Auth(db).Refresh(new AuthRefreshRequest(first.RefreshToken), CancellationToken.None));
        Assert.IsType<UnauthorizedObjectResult>(await Auth(db).Refresh(new AuthRefreshRequest(second.RefreshToken), CancellationToken.None));
    }

    [Fact]
    public async Task Blocked_user_cannot_refresh()
    {
        await using var db = NewDb();
        var token = Assert.IsType<TokenResponse>(Assert.IsType<OkObjectResult>(
            await Auth(db).Register(NewUser(), CancellationToken.None)).Value);
        var user = await db.Users.SingleAsync();
        user.Status = UserStatus.Blocked;
        await db.SaveChangesAsync();

        var result = await Auth(db).Refresh(new AuthRefreshRequest(token.RefreshToken), CancellationToken.None);

        var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result);
        Assert.Equal("account_inactive", Assert.IsType<ApiError>(unauthorized.Value).Code);
    }

    [Fact]
    public async Task Blocked_status_is_not_revealed_without_the_password()
    {
        await using var db = NewDb();
        await Auth(db).Register(NewUser(), CancellationToken.None);
        var user = await db.Users.SingleAsync();
        user.Status = UserStatus.Blocked;
        await db.SaveChangesAsync();

        var result = await Auth(db).Login(new AuthLoginRequest("rotate@example.com", "wrong-password"), CancellationToken.None);

        var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result);
        Assert.Equal("invalid_credentials", Assert.IsType<ApiError>(unauthorized.Value).Code);
    }

    private sealed class ThrowingOtp : IOtpService
    {
        public Task<string> IssueAsync(string destination, CancellationToken ct = default) => throw new InvalidOperationException();
        public Task<bool> VerifyAsync(string destination, string code, CancellationToken ct = default) => throw new InvalidOperationException();
    }

    private sealed class DevEnv : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "PacaRent.Tests";
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

/// <summary>Pipeline-level behaviour: versioned + legacy routes, ApiError on 401.</summary>
public class ApiPipelineTests(PacaRentWebApplicationFactory factory) : IClassFixture<PacaRentWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Versioned_route_works()
    {
        var response = await _client.GetAsync("/api/v1/partners");
        response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.Contains("X-Total-Count"));
        Assert.False(response.Headers.Contains("Deprecation"));
    }

    [Fact]
    public async Task Legacy_route_is_rewritten_and_marked_deprecated()
    {
        var response = await _client.GetAsync("/api/categories");
        response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.Contains("Deprecation"));
    }

    [Fact]
    public async Task Unauthenticated_request_gets_api_error_body()
    {
        var response = await _client.GetAsync("/api/v1/bookings");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("unauthorized", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Invalid_body_gets_validation_error_shape()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new { login = "", password = "" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation_error", body.GetProperty("code").GetString());
    }
}
