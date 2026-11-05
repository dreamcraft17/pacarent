using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PacaRent.Api.Controllers;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Tests;

public class PartnersSearchTests
{
    private static PartnersController BuildController(PacaRentDbContext db) =>
        new(db, new NoOpDocuments(), new NoOpNotify(), new AuditService(db))
        {
            ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
            {
                HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext(),
            },
        };

    private static PacaRentDbContext NewDb() =>
        new(new DbContextOptionsBuilder<PacaRentDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task Search_ignores_partner_without_profile_or_partner_profile()
    {
        await using var db = NewDb();
        var brokenId = Guid.NewGuid();
        var goodId = Guid.NewGuid();

        db.Users.Add(new User
        {
            Id = brokenId,
            Email = "broken@example.com",
            PasswordHash = "x",
            Role = UserRole.Partner,
            Status = UserStatus.Active,
            PartnerProfile = new PartnerProfile
            {
                UserId = brokenId,
                VerificationStatus = VerificationStatus.Approved,
                Bio = "ghost",
            },
        });

        db.Users.Add(new User
        {
            Id = goodId,
            Email = "good@example.com",
            PasswordHash = "x",
            Role = UserRole.Partner,
            Status = UserStatus.Active,
            Profile = new UserProfile
            {
                UserId = goodId,
                FullName = "Mitra OK",
                BirthDate = new DateOnly(1999, 1, 1),
                City = "Jakarta",
            },
            PartnerProfile = new PartnerProfile
            {
                UserId = goodId,
                VerificationStatus = VerificationStatus.Approved,
                Bio = "Siap nemenin",
            },
        });
        await db.SaveChangesAsync();

        var controller = BuildController(db);
        var result = await controller.Search(null, null, null, null, null, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var payload = Assert.IsAssignableFrom<IEnumerable<object>>(ok.Value);
        Assert.Single(payload);
    }

}
