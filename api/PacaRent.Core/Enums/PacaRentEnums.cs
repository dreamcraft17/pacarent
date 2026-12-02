namespace PacaRent.Core.Enums;

public enum UserRole
{
    User = 0,
    Partner = 1,
    Admin = 2
}

public enum UserStatus
{
    Active = 0,
    Blocked = 1
}

public enum Gender
{
    Male = 0,
    Female = 1,
    Undisclosed = 2
}

public enum VerificationStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

public enum BookingStatus
{
    PendingPartner = 0,
    Accepted = 1,
    Paid = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5,
    Refunded = 6,
    Disputed = 7,

    // Janji Temu (appointment) lifecycle. Nilai lama TIDAK diubah/dihapus supaya data historis
    // dan kompatibilitas API tetap aman. Pemetaan nama tampilan ada di AppointmentLifecycle.
    /// <summary>Talent menolak request (sebelumnya dicatat sebagai Cancelled).</summary>
    Declined = 8,
    /// <summary>Request tidak dijawab sampai batas waktu, atau jadwal lewat tanpa dikonfirmasi.</summary>
    Expired = 9,
    /// <summary>Salah satu pihak melaporkan pihak lain tidak datang. Hanya setelah jadwal lewat.</summary>
    NoShowReported = 10
}

public enum PaymentStatus
{
    Pending = 0,
    Held = 1,
    Released = 2,
    Refunded = 3
}

public enum ReportStatus
{
    New = 0,
    InProgress = 1,
    Resolved = 2
}

public enum ReportTargetType
{
    User = 0,
    Partner = 1,
    Booking = 2,
    Review = 3
}

public enum NotificationType
{
    Booking = 0,
    Payment = 1,
    Verification = 2,
    Report = 3,
    System = 4
}

/// <summary>Ladder membership ala Bumble/Tinder/TanTan — lihat docs/research/dating-app-membership-patterns-2026-10-17.md.
/// Plus/Pro berlaku untuk customer; PendampingPro khusus mitra (partner).</summary>
public enum SubscriptionTier
{
    Free = 0,
    Plus = 1,
    Pro = 2,
    PendampingPro = 3
}

public enum SubscriptionStatus
{
    Pending = 0,
    Active = 1,
    Cancelled = 2,
    Expired = 3
}
