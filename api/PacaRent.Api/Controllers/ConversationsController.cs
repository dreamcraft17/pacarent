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
    public async Task<IActionResult> List([FromQuery] int? limit, [FromQuery] int? offset, [FromQuery] string? q, [FromQuery] bool archived, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var (take, skip) = Page(limit, offset);

        var query = db.Conversations.AsNoTracking()
            .Where(x => x.UserId == userId || x.PartnerId == userId)
            // Request yang ditolak tidak muncul lagi untuk penerimanya; blokir menyembunyikan percakapan.
            .Where(x => x.RequestStatus != 2 || x.UserId == userId)
            .Where(x => !db.UserBlocks.Any(b => b.BlockerId == userId && (b.BlockedId == x.UserId || b.BlockedId == x.PartnerId)))
            .Where(x => archived
                ? (x.UserId == userId ? x.ArchivedByUser : x.ArchivedByPartner)
                : !(x.UserId == userId ? x.ArchivedByUser : x.ArchivedByPartner));
        var term = q?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            var t = term.ToLower();
            query = query.Where(x =>
                x.User.Profile!.FullName.ToLower().Contains(t) ||
                x.Partner.Profile!.FullName.ToLower().Contains(t) ||
                db.Messages.Any(m => m.ConversationId == x.Id && m.Text.ToLower().Contains(t)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.UpdatedAt)
            .Skip(skip)
            .Take(take)
            .Select(x => new
            {
                x.Id,
                x.UserId,
                x.UpdatedAt,
                x.RequestStatus,
                Muted = x.UserId == userId ? x.MutedByUser : x.MutedByPartner,
                Archived = x.UserId == userId ? x.ArchivedByUser : x.ArchivedByPartner,
                Unread = db.Messages.Count(m => m.ConversationId == x.Id && m.SenderId != userId
                    && m.SentAt > ((x.UserId == userId ? x.UserReadAt : x.PartnerReadAt) ?? DateTime.MinValue)),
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
                x.UpdatedAt,
                x.RequestStatus switch { 0 => "pending", 2 => "declined", _ => "accepted" },
                x.Unread, x.Muted, x.Archived,
                IsIncomingRequest: x.RequestStatus == 0 && x.UserId != userId);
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

        if (await db.IsBlockedBetweenAsync(userId.Value, req.PartnerId, ct))
        {
            return StatusCode(403, new ApiError("blocked", "Tidak bisa memulai chat dengan pengguna ini."));
        }

        var now = DateTime.UtcNow;
        var conversation = await db.Conversations.FirstOrDefaultAsync(
            x => x.UserId == userId && x.PartnerId == req.PartnerId, ct);
        var created = conversation is null;
        if (created && !AvailabilityRules.AcceptsRequests(partner.PartnerProfile!.AvailabilityStatus, partner.PartnerProfile.PausedUntil, now))
        {
            return Conflict(new ApiError("partner_not_accepting", "Talent ini lagi tidak menerima request."));
        }

        if (!created && conversation!.RequestStatus == 2)
        {
            return StatusCode(403, new ApiError("chat_declined", "Request chat kamu sudah ditolak."));
        }
        if (conversation is null)
        {
            conversation = new Conversation
            {
                Id = Guid.NewGuid(),
                UserId = userId.Value,
                PartnerId = req.PartnerId,
                RequestStatus = 0, // chat request: talent harus menerima dulu
                UserReadAt = now,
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

        var otherId = conversation.UserId == userId ? conversation.PartnerId : conversation.UserId;
        if (await db.IsBlockedBetweenAsync(userId.Value, otherId, ct))
        {
            return StatusCode(403, new ApiError("blocked", "Tidak bisa mengirim pesan ke pengguna ini."));
        }

        if (conversation.RequestStatus == 2)
        {
            return StatusCode(403, new ApiError("chat_declined", "Request chat ini sudah ditolak."));
        }

        if (conversation.RequestStatus == 0)
        {
            if (conversation.UserId == userId)
            {
                // Customer hanya boleh satu pesan pembuka sampai talent menerima.
                var already = await db.Messages.AnyAsync(m => m.ConversationId == id && m.SenderId == userId, ct);
                if (already) return Conflict(new ApiError("request_pending", "Tunggu talent menerima request chat dulu ya."));
            }
            else
            {
                conversation.RequestStatus = 1; // talent membalas = menerima
            }
        }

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
        var recipientMuted = conversation.UserId == recipientId ? conversation.MutedByUser : conversation.MutedByPartner;
        if (!recipientMuted)
        {
            await notify.NotifyAsync(recipientId, NotificationType.Booking, "Pesan baru", "Ada pesan baru di chat PacaRent kamu.", ct);
        }
        await audit.LogAsync(userId, "send_conversation_message", "conversation", id.ToString(), new { messageId = message.Id }, ct);
        return Created($"{ApiVersioning.Prefix}/conversations/{id}/messages", message.ToDto());
    }

    [HttpPost("{id:guid}/accept")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public Task<IActionResult> Accept(Guid id, CancellationToken ct) => Respond(id, 1, ct);

    [HttpPost("{id:guid}/decline")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public Task<IActionResult> Decline(Guid id, CancellationToken ct) => Respond(id, 2, ct);

    private async Task<IActionResult> Respond(Guid id, int status, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var c = await db.Conversations.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return NotFoundError("conversation_not_found", "Chat tidak ditemukan.");
        if (c.PartnerId != userId) return ForbiddenError("Hanya talent yang bisa menjawab request chat.");
        if (c.RequestStatus != 0) return Conflict(new ApiError("not_pending", "Request chat ini sudah dijawab."));
        c.RequestStatus = status;
        c.PartnerReadAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(userId, status == 1 ? "accept_chat_request" : "decline_chat_request", "conversation", id.ToString(), null, ct);
        if (status == 1)
        {
            await notify.NotifyAsync(c.UserId, NotificationType.Booking, "Request chat diterima", "Talent menerima request chat kamu.", ct);
        }
        return Ok(new { id, requestStatus = status == 1 ? "accepted" : "declined" });
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var c = await db.Conversations.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return NotFoundError("conversation_not_found", "Chat tidak ditemukan.");
        if (!CanAccess(c)) return ForbiddenError();
        var now = DateTime.UtcNow;
        if (c.UserId == userId) c.UserReadAt = now; else c.PartnerReadAt = now;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    public record ToggleRequest(bool Value);

    [HttpPut("{id:guid}/mute")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public Task<IActionResult> Mute(Guid id, [FromBody] ToggleRequest req, CancellationToken ct) => Toggle(id, req.Value, mute: true, ct);

    [HttpPut("{id:guid}/archive")]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public Task<IActionResult> Archive(Guid id, [FromBody] ToggleRequest req, CancellationToken ct) => Toggle(id, req.Value, mute: false, ct);

    private async Task<IActionResult> Toggle(Guid id, bool value, bool mute, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var c = await db.Conversations.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return NotFoundError("conversation_not_found", "Chat tidak ditemukan.");
        if (!CanAccess(c)) return ForbiddenError();
        var isUser = c.UserId == userId;
        if (mute) { if (isUser) c.MutedByUser = value; else c.MutedByPartner = value; }
        else { if (isUser) c.ArchivedByUser = value; else c.ArchivedByPartner = value; }
        await db.SaveChangesAsync(ct);
        return Ok(new { id, value });
    }

    private bool CanAccess(Conversation conversation)
    {
        var userId = CurrentUserId;
        return userId is not null && (conversation.UserId == userId || conversation.PartnerId == userId);
    }
}
