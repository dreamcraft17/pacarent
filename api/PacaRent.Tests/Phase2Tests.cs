using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PacaRent.Api.Controllers;
using PacaRent.Api.Models;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Core.Options;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Tests;

public class Phase2RuleTests
{
    [Fact]
    public void Availability_available_accepts_requests()
        => Assert.True(AvailabilityRules.AcceptsRequests(AvailabilityRules.Available, null, DateTime.UtcNow));

    [Theory]
    [InlineData(AvailabilityRules.Busy)]
    [InlineData(AvailabilityRules.TemporarilyUnavailable)]
    public void Availability_not_available_blocks_until_pause_ends(int status)
    {
        var now = DateTime.UtcNow;
        Assert.False(AvailabilityRules.AcceptsRequests(status, null, now));
        Assert.False(AvailabilityRules.AcceptsRequests(status, now.AddHours(1), now));
        Assert.True(AvailabilityRules.AcceptsRequests(status, now.AddMinutes(-1), now));
    }

    [Fact]
    public void Completeness_full_profile_is_100()
    {
        var r = ProfileCompleteness.Compute(true, true, 80, true, true, true, 3, true);
        Assert.Equal(100, r.Score);
        Assert.Empty(r.Missing);
    }

    [Fact]
    public void Completeness_lists_what_is_missing()
    {
        var r = ProfileCompleteness.Compute(false, true, 10, true, false, true, 1, false);
        Assert.Contains("photo", r.Missing);
        Assert.Contains("bio", r.Missing); // bio < 50 karakter
        Assert.Contains("gallery", r.Missing);
        Assert.Contains("verification", r.Missing);
        Assert.Equal(25, r.Score); // category 15 + city 10
    }

    [Fact]
    public void ReportCategories_validates()
    {
        Assert.True(ReportCategories.IsValid("harassment"));
        Assert.False(ReportCategories.IsValid("nonsense"));
        Assert.False(ReportCategories.IsValid(null));
    }

    private static byte[] Jpeg(bool withExif)
    {
        var ms = new MemoryStream();
        ms.Write([0xFF, 0xD8]);
        ms.Write([0xFF, 0xE0, 0x00, 0x04, 0x4A, 0x46]); // APP0
        if (withExif) ms.Write([0xFF, 0xE1, 0x00, 0x08, 0x45, 0x78, 0x69, 0x66, 0x47, 0x50]); // APP1 "ExifGP"
        ms.Write([0xFF, 0xDA, 0x00, 0x02, 0x11, 0x22, 0x33, 0xFF, 0xD9]); // SOS + data + EOI
        return ms.ToArray();
    }

    [Fact]
    public void Detect_uses_bytes_not_extension()
    {
        Assert.Equal("image/jpeg", ImageSanitizer.Detect(Jpeg(false)));
        Assert.Null(ImageSanitizer.Detect("<html>not an image</html>"u8.ToArray()));
        Assert.Null(ImageSanitizer.Detect([]));
    }

    [Fact]
    public void Strip_jpeg_removes_exif_keeps_pixels()
    {
        var clean = ImageSanitizer.Strip(Jpeg(true), "image/jpeg")!;
        Assert.Equal(Jpeg(false), clean);
        Assert.False(ContainsPair(clean, 0xFF, 0xE1));
    }

    private static bool ContainsPair(byte[] d, byte a, byte b)
    {
        for (var i = 0; i < d.Length - 1; i++) if (d[i] == a && d[i + 1] == b) return true;
        return false;
    }

    [Fact]
    public void Strip_jpeg_rejects_truncated_file()
        => Assert.Null(ImageSanitizer.Strip([0xFF, 0xD8, 0xFF, 0xE1, 0x00, 0xFF, 0x01], "image/jpeg"));

    private static byte[] PngChunk(string type, byte[] data)
    {
        var ms = new MemoryStream();
        ms.Write([(byte)(data.Length >> 24), (byte)(data.Length >> 16), (byte)(data.Length >> 8), (byte)data.Length]);
        ms.Write(System.Text.Encoding.ASCII.GetBytes(type));
        ms.Write(data);
        ms.Write([0, 0, 0, 0]); // CRC dummy (tidak diverifikasi, chunk dibuang/dipertahankan utuh)
        return ms.ToArray();
    }

    [Fact]
    public void Strip_png_removes_text_and_exif_chunks()
    {
        var ms = new MemoryStream();
        ms.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        ms.Write(PngChunk("IHDR", new byte[13]));
        ms.Write(PngChunk("tEXt", "Author\0secret"u8.ToArray()));
        ms.Write(PngChunk("eXIf", [1, 2, 3, 4]));
        ms.Write(PngChunk("IDAT", [9, 9]));
        ms.Write(PngChunk("IEND", []));
        var clean = ImageSanitizer.Strip(ms.ToArray(), "image/png")!;
        var text = System.Text.Encoding.Latin1.GetString(clean);
        Assert.DoesNotContain("tEXt", text);
        Assert.DoesNotContain("eXIf", text);
        Assert.Contains("IDAT", text);
        Assert.Contains("IEND", text);
    }
}

public class Phase2ControllerTests
{
    private static PacaRentDbContext NewDb() =>
        new(new DbContextOptionsBuilder<PacaRentDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static T Ctx<T>(T c, Guid userId, UserRole role) where T : ControllerBase
    {
        c.ControllerContext = new ControllerContext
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
        return c;
    }

    private static (Guid customer, Guid partner) Seed(PacaRentDbContext db, int availability = 0)
    {
        var c = Guid.NewGuid();
        var p = Guid.NewGuid();
        db.Users.AddRange(
            new User { Id = c, Email = "c@x.com", PasswordHash = "x", Role = UserRole.User, Status = UserStatus.Active, Profile = new UserProfile { UserId = c, FullName = "Cust" } },
            new User
            {
                Id = p, Email = "p@x.com", PasswordHash = "x", Role = UserRole.Partner, Status = UserStatus.Active,
                Profile = new UserProfile { UserId = p, FullName = "Tala" },
                PartnerProfile = new PartnerProfile { UserId = p, VerificationStatus = VerificationStatus.Approved, AvailabilityStatus = availability },
            });
        db.SaveChanges();
        return (c, p);
    }

    private static ConversationsController Conv(PacaRentDbContext db, Guid u, UserRole r = UserRole.User) =>
        Ctx(new ConversationsController(db, new NoOpNotify(), new AuditService(db)), u, r);

    [Fact]
    public async Task Favorites_add_is_idempotent_and_removable()
    {
        await using var db = NewDb();
        var (c, p) = Seed(db);
        var ctl = Ctx(new FavoritesController(db), c, UserRole.User);
        Assert.IsType<NoContentResult>(await ctl.Add(p, default));
        Assert.IsType<NoContentResult>(await ctl.Add(p, default));
        Assert.Equal(1, await db.FavoriteTalents.CountAsync());
        Assert.IsType<NoContentResult>(await ctl.Remove(p, default));
        Assert.Equal(0, await db.FavoriteTalents.CountAsync());
    }

    [Fact]
    public async Task Favorites_rejects_self_and_unknown()
    {
        await using var db = NewDb();
        var (c, _) = Seed(db);
        var ctl = Ctx(new FavoritesController(db), c, UserRole.User);
        Assert.IsType<BadRequestObjectResult>(await ctl.Add(c, default));
        Assert.IsType<NotFoundObjectResult>(await ctl.Add(Guid.NewGuid(), default));
    }

    [Fact]
    public async Task Block_removes_favorites_and_is_listed()
    {
        await using var db = NewDb();
        var (c, p) = Seed(db);
        await Ctx(new FavoritesController(db), c, UserRole.User).Add(p, default);
        var blocks = Ctx(new BlocksController(db, new AuditService(db)), c, UserRole.User);
        Assert.IsType<NoContentResult>(await blocks.Block(p, default));
        Assert.Equal(0, await db.FavoriteTalents.CountAsync());
        Assert.True(await db.UserBlocks.AnyAsync(b => b.BlockerId == c && b.BlockedId == p));
        Assert.IsType<BadRequestObjectResult>(await blocks.Block(c, default));
    }

    [Fact]
    public async Task Blocked_user_cannot_open_chat_or_save_favorite_either_direction()
    {
        await using var db = NewDb();
        var (c, p) = Seed(db);
        // Talent memblokir customer
        await Ctx(new BlocksController(db, new AuditService(db)), p, UserRole.Partner).Block(c, default);

        var chat = await Conv(db, c).Create(new CreateConversationRequest(p, "halo"), default);
        Assert.Equal(403, Assert.IsType<ObjectResult>(chat).StatusCode);

        var fav = await Ctx(new FavoritesController(db), c, UserRole.User).Add(p, default);
        Assert.Equal(403, Assert.IsType<ObjectResult>(fav).StatusCode);
    }

    [Fact]
    public async Task Chat_request_flow_pending_then_accept()
    {
        await using var db = NewDb();
        var (c, p) = Seed(db);
        var created = await Conv(db, c).Create(new CreateConversationRequest(p, "halo kak"), default);
        Assert.IsType<CreatedResult>(created);
        var conv = await db.Conversations.SingleAsync();
        Assert.Equal(0, conv.RequestStatus);

        // customer tidak boleh kirim pesan kedua sebelum diterima
        var second = await Conv(db, c).Send(conv.Id, new SendChatMessageRequest("lagi"), default);
        Assert.Equal("request_pending", Assert.IsType<ApiError>(Assert.IsType<ConflictObjectResult>(second).Value).Code);

        // customer tidak bisa menerima requestnya sendiri
        Assert.IsType<ObjectResult>(await Conv(db, c).Accept(conv.Id, default));

        Assert.IsType<OkObjectResult>(await Conv(db, p, UserRole.Partner).Accept(conv.Id, default));
        Assert.IsType<CreatedResult>(await Conv(db, c).Send(conv.Id, new SendChatMessageRequest("makasih"), default));
    }

    [Fact]
    public async Task Chat_request_decline_blocks_further_messages()
    {
        await using var db = NewDb();
        var (c, p) = Seed(db);
        await Conv(db, c).Create(new CreateConversationRequest(p, "halo"), default);
        var conv = await db.Conversations.SingleAsync();
        Assert.IsType<OkObjectResult>(await Conv(db, p, UserRole.Partner).Decline(conv.Id, default));
        var send = await Conv(db, c).Send(conv.Id, new SendChatMessageRequest("hei"), default);
        Assert.Equal(403, Assert.IsType<ObjectResult>(send).StatusCode);
    }

    [Fact]
    public async Task Chat_request_rejected_when_talent_not_accepting()
    {
        await using var db = NewDb();
        var (c, p) = Seed(db, availability: AvailabilityRules.Busy);
        var res = await Conv(db, c).Create(new CreateConversationRequest(p, "halo"), default);
        Assert.Equal("partner_not_accepting", Assert.IsType<ApiError>(Assert.IsType<ConflictObjectResult>(res).Value).Code);
    }

    [Fact]
    public async Task Unread_mute_archive_and_search()
    {
        await using var db = NewDb();
        var (c, p) = Seed(db);
        var cc = Conv(db, c);
        await cc.Create(new CreateConversationRequest(p, "cari kopi bareng"), default);
        var conv = await db.Conversations.SingleAsync();

        // talent melihat 1 unread dan request masuk
        var list = Assert.IsType<OkObjectResult>(await Conv(db, p, UserRole.Partner).List(null, null, null, false, default));
        var item = Assert.Single(Assert.IsAssignableFrom<IEnumerable<ConversationSummaryDto>>(list.Value));
        Assert.Equal(1, item.Unread);
        Assert.True(item.IsIncomingRequest);

        await Conv(db, p, UserRole.Partner).MarkRead(conv.Id, default);
        list = Assert.IsType<OkObjectResult>(await Conv(db, p, UserRole.Partner).List(null, null, null, false, default));
        Assert.Equal(0, Assert.Single(Assert.IsAssignableFrom<IEnumerable<ConversationSummaryDto>>(list.Value)).Unread);

        // cari lewat isi pesan, lalu arsip
        list = Assert.IsType<OkObjectResult>(await cc.List(null, null, "KOPI", false, default));
        Assert.Single(Assert.IsAssignableFrom<IEnumerable<ConversationSummaryDto>>(list.Value));
        list = Assert.IsType<OkObjectResult>(await cc.List(null, null, "tidak ada", false, default));
        Assert.Empty(Assert.IsAssignableFrom<IEnumerable<ConversationSummaryDto>>(list.Value));

        await cc.Archive(conv.Id, new ConversationsController.ToggleRequest(true), default);
        list = Assert.IsType<OkObjectResult>(await cc.List(null, null, null, false, default));
        Assert.Empty(Assert.IsAssignableFrom<IEnumerable<ConversationSummaryDto>>(list.Value));
        list = Assert.IsType<OkObjectResult>(await cc.List(null, null, null, true, default));
        Assert.Single(Assert.IsAssignableFrom<IEnumerable<ConversationSummaryDto>>(list.Value));

        await cc.Mute(conv.Id, new ConversationsController.ToggleRequest(true), default);
        Assert.True((await db.Conversations.SingleAsync()).MutedByUser);
    }

    [Fact]
    public async Task Talent_availability_validates_and_saves()
    {
        await using var db = NewDb();
        var (_, p) = Seed(db);
        var ctl = Ctx(new TalentController(db, new AuditService(db)), p, UserRole.Partner);
        Assert.IsType<BadRequestObjectResult>(await ctl.SetAvailability(new TalentController.AvailabilityRequest("zzz", null), default));
        Assert.IsType<BadRequestObjectResult>(await ctl.SetAvailability(new TalentController.AvailabilityRequest("busy", DateTime.UtcNow.AddDays(-1)), default));
        Assert.IsType<OkObjectResult>(await ctl.SetAvailability(new TalentController.AvailabilityRequest("busy", DateTime.UtcNow.AddDays(3)), default));
        Assert.Equal(AvailabilityRules.Busy, (await db.PartnerProfiles.SingleAsync()).AvailabilityStatus);
        Assert.IsType<OkObjectResult>(await ctl.SetAvailability(new TalentController.AvailabilityRequest("available", DateTime.UtcNow.AddDays(3)), default));
        Assert.Null((await db.PartnerProfiles.SingleAsync()).PausedUntil);
    }

    [Fact]
    public async Task Talent_center_has_no_money_fields()
    {
        await using var db = NewDb();
        var (_, p) = Seed(db);
        var ctl = Ctx(new TalentController(db, new AuditService(db)), p, UserRole.Partner);
        var ok = Assert.IsType<OkObjectResult>(await ctl.Center(default));
        var json = System.Text.Json.JsonSerializer.Serialize(ok.Value).ToLowerInvariant();
        foreach (var bad in new[] { "earning", "payout", "balance", "revenue", "income", "amount" })
            Assert.DoesNotContain(bad, json);
        Assert.Contains("completeness", json);
    }

    [Fact]
    public async Task Report_requires_valid_category()
    {
        await using var db = NewDb();
        var (c, p) = Seed(db);
        var ctl = Ctx(new ReportsController(db, new NoOpNotify(), new AuditService(db)), c, UserRole.User);
        var bad = await ctl.Create(new CreateReportRequest("User", p, "alasan", "detail", "bukan_kategori"), default);
        Assert.Equal("invalid_category", Assert.IsType<ApiError>(Assert.IsType<BadRequestObjectResult>(bad).Value).Code);
        var ok = await ctl.Create(new CreateReportRequest("User", p, "alasan", "detail", "harassment"), default);
        Assert.IsType<CreatedResult>(ok);
        Assert.Equal("harassment", (await db.Reports.SingleAsync()).Category);
    }

    [Fact]
    public async Task Review_only_by_customer_for_completed_appointment()
    {
        await using var db = NewDb();
        var (c, p) = Seed(db);
        var b = new Booking { Id = Guid.NewGuid(), UserId = c, PartnerId = p, Status = BookingStatus.Completed, ScheduledAt = DateTime.UtcNow.AddDays(-1), DurationHours = 2, CategoryId = 1, MeetingLocation = "Kafe X" };
        db.Bookings.Add(b);
        await db.SaveChangesAsync();

        var byPartner = Ctx(new ReviewsController(db, new AuditService(db)), p, UserRole.Partner);
        Assert.Equal(403, Assert.IsType<ObjectResult>(await byPartner.Create(new CreateReviewRequest(b.Id, c, 5, "x"), default)).StatusCode);

        var byCustomer = Ctx(new ReviewsController(db, new AuditService(db)), c, UserRole.User);
        Assert.IsType<CreatedResult>(await byCustomer.Create(new CreateReviewRequest(b.Id, p, 5, "mantap"), default));
    }
}
