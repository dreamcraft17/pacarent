using System.Text.Json;
using PacaRent.Core.Entities;

namespace PacaRent.Api.Models;

public static class DtoMapper
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<string> ReadServices(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return Array.Empty<string>();
        try { return JsonSerializer.Deserialize<string[]>(raw, JsonOptions) ?? []; }
        catch (JsonException) { return Array.Empty<string>(); }
    }

    public static string WriteServices(IEnumerable<string> services) => JsonSerializer.Serialize(services, JsonOptions);

    /// <summary>Requires Category and Payment to be loaded if they should appear in the DTO.</summary>
    public static BookingDto ToDto(this Booking b) => new(
        b.Id,
        b.UserId,
        b.PartnerId,
        b.CategoryId,
        b.Category is null ? null : new CategoryDto(b.Category.Id, b.Category.Name),
        b.ScheduledAt,
        b.DurationHours,
        b.MeetingLocation,
        b.Notes,
        b.Status,
        b.CreatedAt,
        b.PartnerRespondBy,
        b.CompletedAt,
        b.ClaimDeadline,
        b.TotalAmount,
        b.IsPriorityBooking,
        b.Payment is null ? null : new BookingPaymentDto(b.Payment.Id, b.Payment.Status, b.Payment.Amount, b.Payment.PlatformFee));

    public static ChatMessageDto ToDto(this Message m) => new(m.Id, m.SenderId, m.Text, m.SentAt);

    public static ReviewDto ToDto(this Review r) => new(r.Id, r.BookingId, r.TargetId, r.Rating, r.Comment, r.CreatedAt);

    public static ReportDto ToDto(this Report r) =>
        new(r.Id, r.ReporterId, r.TargetType, r.TargetId, r.Reason, r.Description, r.Status, r.HandledBy, r.CreatedAt);

    public static NotificationDto ToDto(this Notification n) => new(n.Id, n.Type, n.Title, n.Body, n.IsRead, n.CreatedAt);

    public static SubscriptionDto ToDto(this Subscription s) =>
        new(s.Id, s.Tier, s.Status, s.StartedAt, s.CurrentPeriodEnd, s.CancelledAt, s.BoostUsedThisPeriod);

    public static AuditLogDto ToDto(this AuditLog l) => new(l.Id, l.ActorId, l.Action, l.Entity, l.EntityId, l.PayloadJson, l.CreatedAt);

    public static PublicProfileDto ToPublicDto(this UserProfile p) => new(p.FullName, p.City, p.PhotoUrl, p.Gender);

    public static AuthMeProfileDto ToMeDto(this UserProfile p) => new(
        p.FullName,
        p.City,
        p.PhotoUrl,
        p.EmergencyContactName,
        p.EmergencyContactPhone,
        p.BirthDate,
        p.Gender);

    public static AuthMeResponse ToMeResponse(this User u) =>
        new(u.Id, u.Email, u.Phone, u.Role.ToString(), u.Profile?.ToMeDto(), u.ContactVerifiedAt is not null);

    public static PartnerVerificationDto ToVerificationDto(this PartnerProfile p) =>
        new(p.UserId, p.VerificationStatus, p.VerifiedAt, p.RejectionReason);

    public static AdminPaymentDto ToAdminDto(this Payment p) =>
        new(p.Id, p.BookingId, p.Amount, p.PlatformFee, p.Status, p.HeldAt, p.ReleasedAt, p.Booking.Status);
}
