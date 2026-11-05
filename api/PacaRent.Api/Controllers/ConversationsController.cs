using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PacaRent.Api.Extensions;
using PacaRent.Api.Models;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Controllers;

[Route("api/v1/conversations")]
[Authorize]
public class ConversationsController(
    PacaRentDbContext db,
    INotificationService notify,
    IAuditService audit) : ApiControllerBase
{
    private const int MaxMessagePage = 500;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? limit, [FromQuery] int? offset, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var (take, skip) = Page(limit, offset);

        var q = db.Conversations.AsNoTracking().Where(x => x.UserId == userId || x.PartnerId == userId);
        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(x => x.UpdatedAt)
            .Skip(skip)
            .Take(take)
            .Select(x => new
            {
                x.Id,
                x.UserId,
                x.UpdatedAt,
                User = new { x.User.Id, x.User.Profile!.FullName, x.User.Profile.City, x.User.Profile.PhotoUrl },
                Partner = new { x.Partner.Id, x.Partner.Profile!.FullName, x.Partner.Profile.City, x.Partner.Profile.PhotoUrl },
                LastMessage = db.Messages
                    .Where(m => m.ConversationId == x.Id)
                    .OrderByDescending(m => m.SentAt)
                    .Select(m => new { m.Id, m.SenderId, m.Text, m.SentAt })
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        SetTotalCount(total);
        return Ok(items.Select(x =>
        {
            var other = x.UserId == userId ? x.Partner : x.User;
            return new ConversationSummaryDto(
                x.Id,
                new ConversationPersonDto(other.Id, other.FullName, other.City, other.PhotoUrl),
                x.LastMessage is null ? null : new ChatMessageDto(x.LastMessage.Id, x.LastMessage.SenderId, x.LastMessage.Text, x.LastMessage.SentAt),
                x.UpdatedAt);
        }).ToList());
    }

    /// <summary>Opens (or reuses) the conversation with a partner. 201 when created, 200 when it existed.</summary>
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Create([FromBody] CreateConversationRequest req, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        if (req.PartnerId == userId) return BadRequestError("invalid_partner", "Pilih profil orang lain untuk mulai chat.");

        var opening = req.OpeningMessage?.Trim();
        if (opening is { Length: > BusinessRules.MaxChatMessageLength })
        {
            return BadRequestError("invalid_message", "Pesan maksimal 2.000 karakter.");
        }

        var partner = await db.Users.AsNoTracking().Include(x => x.PartnerProfile)
            .FirstOrDefaultAsync(x => x.Id == req.PartnerId && x.Role == UserRole.Partner && x.Status == UserStatus.Active, ct);
        if (partner?.PartnerProfile?.VerificationStatus != VerificationStatus.Approved)
        {
            return BadRequestError("partner_unavailable", "Profil pendamping ini belum tersedia.");
        }

        var now = DateTime.UtcNow;
        var conversation = await db.Conversations.FirstOrDefaultAsync(
            x => x.UserId == userId && x.PartnerId == req.PartnerId, ct);
        var created = conversation is null;
        if (conversation is null)
        {
            conversation = new Conversation
            {
                Id = Guid.NewGuid(),
                UserId = userId.Value,
                PartnerId = req.PartnerId,
                MessagesJson = "[]",
                CreatedAt = now,
                UpdatedAt = now,
            };
            db.Conversations.Add(conversation);
        }

        Message? firstMessage = null;
        if (!string.IsNullOrWhiteSpace(opening))
        {
            firstMessage = new Message
            {
                Id = Guid.NewGuid(),
                ConversationId = conversation.Id,
                SenderId = userId.Value,
                Text = opening,
                SentAt = now,
            };
            db.Messages.Add(firstMessage);
            conversation.UpdatedAt = now;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (created)
        {
            // Two tabs raced on the unique (UserId, PartnerId) index — the other one won; reuse it.
            db.ChangeTracker.Clear();
            var existing = await db.Conversations.AsNoTracking()
                .FirstAsync(x => x.UserId == userId && x.PartnerId == req.PartnerId, ct);
            return Ok(new { id = existing.Id });
        }

        if (firstMessage is not null)
        {
            await notify.NotifyAsync(req.PartnerId, NotificationType.Booking, "Ada yang ngajak ngobrol", "Ada pesan baru di chat PacaRent kamu.", ct);
            await audit.LogAsync(userId, "send_conversation_message", "conversation", conversation.Id.ToString(), new { messageId = firstMessage.Id }, ct);
        }

        var body = new { id = conversation.Id };
        return created ? Created($"{ApiVersioning.Prefix}/conversations/{conversation.Id}", body) : Ok(body);
    }

    [HttpGet("{id:guid}/messages")]
    public async Task<IActionResult> Messages(Guid id, [FromQuery] DateTime? after, CancellationToken ct)
    {
        var conversation = await db.Conversations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (conversation is null) return NotFoundError("conversation_not_found", "Chat tidak ditemukan.");
        if (!CanAccess(conversation)) return ForbiddenError();

        var q = db.Messages.AsNoTracking().Where(m => m.ConversationId == id);
        if (after is not null)
        {
            var afterUtc = after.Value.ToUniversalTime();
            q = q.Where(m => m.SentAt > afterUtc);
        }

        var messages = await q.OrderByDescending(m => m.SentAt).Take(MaxMessagePage).ToListAsync(ct);
        return Ok(messages.OrderBy(m => m.SentAt).Select(m => m.ToDto()).ToList());
    }

    [HttpPost("{id:guid}/messages")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Send(Guid id, [FromBody] SendChatMessageRequest req, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var text = req.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text) || text.Length > BusinessRules.MaxChatMessageLength)
        {
            return BadRequestError("invalid_message", "Pesan wajib diisi dan maksimal 2.000 karakter.");
        }

        var conversation = await db.Conversations.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (conversation is null) return NotFoundError("conversation_not_found", "Chat tidak ditemukan.");
        if (!CanAccess(conversation)) return ForbiddenError();

        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = id,
            SenderId = userId.Value,
            Text = text,
            SentAt = DateTime.UtcNow,
        };
        db.Messages.Add(message);
        conversation.UpdatedAt = message.SentAt;
        await db.SaveChangesAsync(ct);

        var recipientId = conversation.UserId == userId ? conversation.PartnerId : conversation.UserId;
        await notify.NotifyAsync(recipientId, NotificationType.Booking, "Pesan baru", "Ada pesan baru di chat PacaRent kamu.", ct);
        await audit.LogAsync(userId, "send_conversation_message", "conversation", id.ToString(), new { messageId = message.Id }, ct);
        return Created($"{ApiVersioning.Prefix}/conversations/{id}/messages", message.ToDto());
    }

    private bool CanAccess(Conversation conversation)
    {
        var userId = CurrentUserId;
        return userId is not null && (conversation.UserId == userId || conversation.PartnerId == userId);
    }
}
