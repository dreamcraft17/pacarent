using System.ComponentModel.DataAnnotations;
using PacaRent.Core.Enums;

namespace PacaRent.Api.Models;

/// <summary>Satu-satunya bentuk body error API. <c>Code</c> stabil (snake_case) untuk dipakai klien,
/// <c>Message</c> untuk ditampilkan ke user.</summary>
public record ApiError(string Code, string Message, object? Detail = null);

// ───────────────────────────── Requests ─────────────────────────────
// Validation attributes sit on the positional parameters: that's where MVC reads
// them for record types (attributes on the generated properties would throw).

public record AuthRegisterRequest(
    // Format checked in the controller: the web form sends "" for the unused contact field.
    [StringLength(254)] string? Email,
    [StringLength(20)] string? Phone,
    string Password,
    [StringLength(100, MinimumLength = 1)] string FullName,
    DateOnly BirthDate,
    [StringLength(100, MinimumLength = 1)] string City,
    bool TermsAccepted,
    Gender? Gender = null);

public record AuthVerifyOtpRequest(
    [StringLength(254, MinimumLength = 3)] string Destination,
    [StringLength(6, MinimumLength = 6)] string Code);

public record AuthResendOtpRequest([StringLength(254, MinimumLength = 3)] string Destination);

public record AuthLoginRequest(
    [StringLength(254, MinimumLength = 1)] string Login,
    [StringLength(128, MinimumLength = 1)] string Password);

/// <summary>Body optional — browser clients send the refresh token as an httpOnly cookie.</summary>
public record AuthRefreshRequest(string? RefreshToken);

public record UpdateProfileRequest(
    [StringLength(100, MinimumLength = 1)] string FullName,
    [StringLength(100, MinimumLength = 1)] string City,
    // Ignored — photo URL is set only by POST /profile/photo. Kept so older clients don't 400.
    string? PhotoUrl,
    [StringLength(100)] string? EmergencyContactName,
    [StringLength(20)] string? EmergencyContactPhone,
    DateOnly BirthDate);

public record PartnerApplyRequest(
    [StringLength(1000, MinimumLength = 1)] string Bio,
    int[] CategoryIds,
    string[] Services,
    [StringLength(1000)] string ServiceDescription,
    IFormFile? Ktp,
    IFormFile? Selfie);

public record CreateBookingRequest(
    Guid PartnerId,
    int CategoryId,
    DateTime ScheduledAt,
    int DurationHours,
    [StringLength(200)] string MeetingLocation,
    [StringLength(1000)] string? Notes);

/// <summary>Body optional. <c>TotalAmount</c> = harga yang disepakati di chat (IDR); wajib diisi
/// sebelum customer bisa checkout kalau pembayaran aktif.</summary>
/// <summary>Body lama diabaikan (PacaRent tidak mengatur harga). Dipertahankan demi kompatibilitas klien lama.</summary>
public record AcceptBookingRequest(decimal? TotalAmount);

public record DisputeBookingRequest([StringLength(1000, MinimumLength = 3)] string Reason);

public record SendChatMessageRequest([StringLength(2000)] string Text);

public record CreateConversationRequest(Guid PartnerId, [StringLength(2000)] string? OpeningMessage);

public record CreateReviewRequest(Guid BookingId, Guid TargetId, int Rating, [StringLength(1000)] string? Comment);

public record CreateReportRequest(
    string TargetType,
    Guid TargetId,
    [StringLength(100, MinimumLength = 1)] string Reason,
    [StringLength(2000)] string Description,
    string? Category = null);

public record RejectPartnerRequest([StringLength(500, MinimumLength = 1)] string Reason);

public record SubscribeRequest(string Tier);

// ───────────────────────────── Responses ─────────────────────────────
// Entities are never serialized directly: they carry password hashes, document
// refs, photo blobs and navigation properties that EF fixes up implicitly.

public record TokenResponse(
    string AccessToken,
    DateTime ExpiresAt,
    string RefreshToken,
    Guid UserId,
    string Role);

public record AuthMeProfileDto(
    string FullName,
    string City,
    string? PhotoUrl,
    string? EmergencyContactName,
    string? EmergencyContactPhone,
    DateOnly BirthDate,
    Gender? Gender);

public record AuthMeResponse(
    Guid Id,
    string? Email,
    string? Phone,
    string Role,
    AuthMeProfileDto? Profile,
    bool ContactVerified);

public record CategoryDto(int Id, string Name);

public record PublicProfileDto(string FullName, string City, string? PhotoUrl, Gender? Gender);

public record PartnerSummaryDto(
    Guid Id,
    string FullName,
    string City,
    string? PhotoUrl,
    string Bio,
    IReadOnlyList<string> Services,
    string ServiceDescription,
    bool Verified,
    IReadOnlyList<string> Categories,
    double Rating,
    int ReviewCount,
    bool Boosted,
    bool PendampingPro,
    string Availability = "available");

public record PartnerPublicProfileDto(
    string Bio,
    IReadOnlyList<string> Services,
    string ServiceDescription,
    VerificationStatus VerificationStatus,
    IReadOnlyList<string> Categories,
    IReadOnlyList<CategoryDto> CategoryOptions);

public record PartnerDetailDto(Guid Id, PublicProfileDto Profile, PartnerPublicProfileDto PartnerProfile);

public record ReviewDto(Guid Id, Guid BookingId, Guid TargetId, int Rating, string? Comment, DateTime CreatedAt);

public record PartnerDetailResponse(PartnerDetailDto Partner, IReadOnlyList<ReviewDto> Reviews, bool PendampingPro, string Availability = "available");

public record BookingPaymentDto(Guid Id, PaymentStatus Status, decimal Amount, decimal PlatformFee);

public record BookingDto(
    Guid Id,
    Guid UserId,
    Guid PartnerId,
    int CategoryId,
    CategoryDto? Category,
    DateTime ScheduledAt,
    int DurationHours,
    string MeetingLocation,
    string? Notes,
    BookingStatus Status,
    DateTime CreatedAt,
    DateTime? PartnerRespondBy,
    DateTime? CompletedAt,
    bool IsPriorityBooking,
    string AppointmentStatus);

public record ChatMessageDto(Guid Id, Guid SenderId, string Text, DateTime SentAt);

public record ConversationPersonDto(Guid Id, string? FullName, string? City, string? PhotoUrl);

public record ConversationSummaryDto(Guid Id, ConversationPersonDto Person, ChatMessageDto? LastMessage, DateTime UpdatedAt,
    string RequestStatus = "accepted", int Unread = 0, bool Muted = false, bool Archived = false, bool IsIncomingRequest = false);

public record ReportDto(
    Guid Id,
    Guid ReporterId,
    ReportTargetType TargetType,
    Guid TargetId,
    string Reason,
    string Description,
    ReportStatus Status,
    Guid? HandledBy,
    DateTime CreatedAt);

public record NotificationDto(Guid Id, NotificationType Type, string Title, string Body, bool IsRead, DateTime CreatedAt);

public record SubscriptionDto(
    Guid Id,
    SubscriptionTier Tier,
    SubscriptionStatus Status,
    DateTime StartedAt,
    DateTime CurrentPeriodEnd,
    DateTime? CancelledAt,
    bool BoostUsedThisPeriod);

public record SubscriptionPlanDto(
    string Tier,
    string Name,
    string Positioning,
    string[] Features,
    decimal PriceIdr,
    string PriceNote,
    string AppliesToRole);

public record SubscriptionMeResponse(
    string Tier,
    string Status,
    DateTime? CurrentPeriodEnd,
    bool BoostUsedThisPeriod,
    int ActiveBookingCount,
    int ActiveBookingCap);

public record PartnerProfileExportDto(
    VerificationStatus VerificationStatus,
    string Bio,
    IReadOnlyList<string> Services,
    string ServiceDescription,
    bool HasKtp,
    bool HasSelfie);

public record DataExportDto(
    AuthMeResponse Account,
    DateTime CreatedAt,
    PartnerProfileExportDto? PartnerProfile,
    IReadOnlyList<BookingDto> Bookings,
    IReadOnlyList<SubscriptionDto> Subscriptions,
    IReadOnlyList<ReviewDto> ReviewsWritten);

// Admin
public record PendingPartnerUserDto(string? Email, string? Phone, PublicProfileDto? Profile);

public record PendingPartnerDto(
    Guid UserId,
    PendingPartnerUserDto User,
    string Bio,
    IReadOnlyList<string> Categories,
    VerificationStatus VerificationStatus,
    bool HasKtp,
    bool HasSelfie);

public record PartnerVerificationDto(Guid UserId, VerificationStatus VerificationStatus, DateTime? VerifiedAt, string? RejectionReason);

public record AdminPaymentDto(
    Guid Id,
    Guid BookingId,
    decimal Amount,
    decimal PlatformFee,
    PaymentStatus Status,
    DateTime? HeldAt,
    DateTime? ReleasedAt,
    BookingStatus BookingStatus);

public record AuditLogDto(Guid Id, Guid? ActorId, string Action, string Entity, string? EntityId, string? PayloadJson, DateTime CreatedAt);
