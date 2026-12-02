using PacaRent.Core.Entities;
using PacaRent.Core.Enums;

namespace PacaRent.Core.Rules;

/// <summary>
/// Aturan Janji Temu (appointment). Tidak ada harga, biaya, pembayaran, escrow, refund.
/// Nama internal (Booking, BookingStatus) dipertahankan demi kompatibilitas API dan data lama.
///
/// Pemetaan: PendingPartner = Requested. Paid/InProgress/Refunded/Disputed hanya muncul di data lama.
/// </summary>
public static class AppointmentLifecycle
{
    public const int MaxDurationHours = 12;

    /// <summary>Nama status untuk klien (stabil, bahasa Inggris, sesuai lifecycle produk).</summary>
    public static string ApiName(BookingStatus status) => status switch
    {
        BookingStatus.PendingPartner => "Requested",
        BookingStatus.Accepted or BookingStatus.Paid or BookingStatus.InProgress => "Accepted",
        BookingStatus.Declined => "Declined",
        BookingStatus.Cancelled or BookingStatus.Refunded => "Cancelled",
        BookingStatus.Completed => "Completed",
        BookingStatus.Expired => "Expired",
        BookingStatus.NoShowReported => "NoShowReported",
        BookingStatus.Disputed => "NoShowReported",
        _ => status.ToString(),
    };

    /// <summary>Status yang menahan slot waktu (dipakai untuk cek tabrakan dan batas request aktif).</summary>
    public static readonly BookingStatus[] SlotHolding =
    [
        BookingStatus.PendingPartner,
        BookingStatus.Accepted,
        BookingStatus.Paid,
        BookingStatus.InProgress,
    ];

    public static bool IsOpen(BookingStatus s) => Array.IndexOf(SlotHolding, s) >= 0;

    public static bool IsFinal(BookingStatus s) => !IsOpen(s);

    /// <summary>Tabel transisi yang diizinkan. Satu-satunya sumber kebenaran, dicek di backend.</summary>
    public static bool CanTransition(BookingStatus from, BookingStatus to) => (from, to) switch
    {
        (BookingStatus.PendingPartner, BookingStatus.Accepted) => true,
        (BookingStatus.PendingPartner, BookingStatus.Declined) => true,
        (BookingStatus.PendingPartner, BookingStatus.Cancelled) => true,
        (BookingStatus.PendingPartner, BookingStatus.Expired) => true,
        (BookingStatus.Accepted, BookingStatus.Cancelled) => true,
        (BookingStatus.Accepted, BookingStatus.Completed) => true,
        (BookingStatus.Accepted, BookingStatus.NoShowReported) => true,
        (BookingStatus.Accepted, BookingStatus.Expired) => true,
        // Data lama (sudah dibayar/berjalan) boleh diselesaikan atau dibatalkan, tanpa efek uang.
        (BookingStatus.Paid, BookingStatus.Cancelled) => true,
        (BookingStatus.Paid, BookingStatus.Completed) => true,
        (BookingStatus.Paid, BookingStatus.NoShowReported) => true,
        (BookingStatus.InProgress, BookingStatus.Completed) => true,
        (BookingStatus.InProgress, BookingStatus.NoShowReported) => true,
        _ => false,
    };

    /// <summary>Selesai hanya boleh ditandai setelah jadwal mulai, bukan sebelum.</summary>
    public static bool CanComplete(Booking b, DateTime now) =>
        CanTransition(b.Status, BookingStatus.Completed) && b.ScheduledAt <= now;

    /// <summary>Lapor tidak datang hanya setelah jadwal + toleransi 30 menit.</summary>
    public static bool CanReportNoShow(Booking b, DateTime now) =>
        CanTransition(b.Status, BookingStatus.NoShowReported) && b.ScheduledAt.AddMinutes(30) <= now;

    public static bool CanCancel(Booking b) => CanTransition(b.Status, BookingStatus.Cancelled);

    /// <summary>Dua janji temu tabrakan kalau rentang waktunya beririsan.</summary>
    public static bool Overlaps(DateTime aStart, int aHours, DateTime bStart, int bHours) =>
        aStart < bStart.AddHours(bHours) && bStart < aStart.AddHours(aHours);

    /// <summary>Hanya customer yang sudah menyelesaikan janji temu dengan talent itu yang boleh memberi ulasan.</summary>
    public static bool CanReview(Booking b, Guid reviewerId) =>
        b.Status == BookingStatus.Completed && b.UserId == reviewerId && b.PartnerId != reviewerId;
}
