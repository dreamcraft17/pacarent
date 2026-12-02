using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Core.Rules;

namespace PacaRent.Tests;

public class AppointmentLifecycleTests
{
    private static Booking Make(BookingStatus status, DateTime at, int hours = 2) =>
        new() { Status = status, ScheduledAt = at, DurationHours = hours, UserId = Guid.NewGuid(), PartnerId = Guid.NewGuid() };

    [Theory]
    [InlineData(BookingStatus.PendingPartner, BookingStatus.Accepted, true)]
    [InlineData(BookingStatus.PendingPartner, BookingStatus.Declined, true)]
    [InlineData(BookingStatus.PendingPartner, BookingStatus.Cancelled, true)]
    [InlineData(BookingStatus.PendingPartner, BookingStatus.Expired, true)]
    [InlineData(BookingStatus.PendingPartner, BookingStatus.Completed, false)]
    [InlineData(BookingStatus.Accepted, BookingStatus.Completed, true)]
    [InlineData(BookingStatus.Accepted, BookingStatus.NoShowReported, true)]
    [InlineData(BookingStatus.Accepted, BookingStatus.Declined, false)]
    [InlineData(BookingStatus.Declined, BookingStatus.Accepted, false)]
    [InlineData(BookingStatus.Expired, BookingStatus.Accepted, false)]
    [InlineData(BookingStatus.Completed, BookingStatus.Cancelled, false)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Accepted, false)]
    [InlineData(BookingStatus.NoShowReported, BookingStatus.Completed, false)]
    public void Transition_table(BookingStatus from, BookingStatus to, bool allowed)
    {
        Assert.Equal(allowed, AppointmentLifecycle.CanTransition(from, to));
    }

    [Theory]
    [InlineData(BookingStatus.PendingPartner, "Requested")]
    [InlineData(BookingStatus.Accepted, "Accepted")]
    [InlineData(BookingStatus.Paid, "Accepted")]
    [InlineData(BookingStatus.Refunded, "Cancelled")]
    [InlineData(BookingStatus.Disputed, "NoShowReported")]
    [InlineData(BookingStatus.Declined, "Declined")]
    [InlineData(BookingStatus.Expired, "Expired")]
    public void Api_names_are_stable(BookingStatus s, string name)
    {
        Assert.Equal(name, AppointmentLifecycle.ApiName(s));
    }

    [Fact]
    public void Complete_only_after_start()
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        Assert.False(AppointmentLifecycle.CanComplete(Make(BookingStatus.Accepted, now.AddHours(1)), now));
        Assert.True(AppointmentLifecycle.CanComplete(Make(BookingStatus.Accepted, now.AddMinutes(-1)), now));
        Assert.False(AppointmentLifecycle.CanComplete(Make(BookingStatus.Declined, now.AddHours(-1)), now));
    }

    [Fact]
    public void No_show_needs_30_minute_grace()
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        Assert.False(AppointmentLifecycle.CanReportNoShow(Make(BookingStatus.Accepted, now.AddMinutes(-29)), now));
        Assert.True(AppointmentLifecycle.CanReportNoShow(Make(BookingStatus.Accepted, now.AddMinutes(-30)), now));
        Assert.False(AppointmentLifecycle.CanReportNoShow(Make(BookingStatus.PendingPartner, now.AddHours(-2)), now));
    }

    [Fact]
    public void Overlap_detection()
    {
        var t = new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc);
        Assert.True(AppointmentLifecycle.Overlaps(t, 2, t.AddHours(1), 2));
        Assert.True(AppointmentLifecycle.Overlaps(t, 2, t, 1));
        Assert.False(AppointmentLifecycle.Overlaps(t, 2, t.AddHours(2), 1)); // back-to-back is fine
        Assert.False(AppointmentLifecycle.Overlaps(t, 2, t.AddHours(-3), 1));
    }

    [Fact]
    public void Only_open_statuses_hold_a_slot()
    {
        Assert.True(AppointmentLifecycle.IsOpen(BookingStatus.PendingPartner));
        Assert.True(AppointmentLifecycle.IsOpen(BookingStatus.Accepted));
        Assert.False(AppointmentLifecycle.IsOpen(BookingStatus.Declined));
        Assert.False(AppointmentLifecycle.IsOpen(BookingStatus.Expired));
        Assert.False(AppointmentLifecycle.IsOpen(BookingStatus.Completed));
    }

    [Fact]
    public void Review_requires_completed_appointment_by_customer()
    {
        var b = Make(BookingStatus.Completed, DateTime.UtcNow.AddDays(-1));
        Assert.True(AppointmentLifecycle.CanReview(b, b.UserId));
        Assert.False(AppointmentLifecycle.CanReview(b, b.PartnerId));
        Assert.False(AppointmentLifecycle.CanReview(b, Guid.NewGuid()));
        b.Status = BookingStatus.Accepted;
        Assert.False(AppointmentLifecycle.CanReview(b, b.UserId));
    }
}
