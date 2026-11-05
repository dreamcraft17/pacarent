using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PacaRent.Api.Controllers;
using PacaRent.Api.Models;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Core.Options;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;
using System.Security.Claims;

namespace PacaRent.Tests;

public class BookingsControllerTests
{
    private static BookingsController BuildController(PacaRentDbContext db, Guid userId)
    {
        var controller = new BookingsController(
            db,
            new NoOpNotify(),
            new AuditService(db),
            new StaticOptionsMonitor<PacaRentSettings>(new PacaRentSettings()))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                        new Claim(ClaimTypes.Role, UserRole.User.ToString()),
                    ], "test")),
                },
            },
        };
        return controller;
    }

    private static PacaRentDbContext NewDb() =>
        new(new DbContextOptionsBuilder<PacaRentDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task Create_rejects_short_meeting_location()
    {
        await using var db = NewDb();
        var customerId = Guid.NewGuid();
        var partnerId = Guid.NewGuid();
        db.Users.AddRange(
            new User
            {
                Id = customerId,
                Email = "c@example.com",
                PasswordHash = "x",
                Role = UserRole.User,
                Status = UserStatus.Active,
            },
            new User
            {
                Id = partnerId,
                Email = "p@example.com",
                PasswordHash = "x",
                Role = UserRole.Partner,
                Status = UserStatus.Active,
                PartnerProfile = new PartnerProfile
                {
                    UserId = partnerId,
                    VerificationStatus = VerificationStatus.Approved,
                },
            });
        await db.SaveChangesAsync();

        var controller = BuildController(db, customerId);
        var req = new CreateBookingRequest(
            PartnerId: partnerId,
            CategoryId: 1,
            ScheduledAt: DateTime.UtcNow.AddDays(2),
            DurationHours: 2,
            MeetingLocation: "ab",
            Notes: null);

        var result = await controller.Create(req, CancellationToken.None);

        var bad = Assert.IsType<BadRequestObjectResult>(result);
        var error = Assert.IsType<ApiError>(bad.Value);
        Assert.Equal("location_invalid", error.Code);
    }

    [Fact]
    public async Task Create_rejects_unapproved_partner()
    {
        await using var db = NewDb();
        var customerId = Guid.NewGuid();
        var partnerId = Guid.NewGuid();
        db.Users.AddRange(
            new User
            {
                Id = customerId,
                Email = "c@example.com",
                PasswordHash = "x",
                Role = UserRole.User,
                Status = UserStatus.Active,
            },
            new User
            {
                Id = partnerId,
                Email = "p@example.com",
                PasswordHash = "x",
                Role = UserRole.Partner,
                Status = UserStatus.Active,
                PartnerProfile = new PartnerProfile
                {
                    UserId = partnerId,
                    VerificationStatus = VerificationStatus.Pending,
                },
            });
        await db.SaveChangesAsync();

        var controller = BuildController(db, customerId);
        var req = new CreateBookingRequest(
            PartnerId: partnerId,
            CategoryId: 1,
            ScheduledAt: DateTime.UtcNow.AddDays(2),
            DurationHours: 2,
            MeetingLocation: "Cafe Senayan",
            Notes: null);

        var result = await controller.Create(req, CancellationToken.None);

        var bad = Assert.IsType<BadRequestObjectResult>(result);
        var error = Assert.IsType<ApiError>(bad.Value);
        Assert.Equal("partner_unavailable", error.Code);
    }

}
