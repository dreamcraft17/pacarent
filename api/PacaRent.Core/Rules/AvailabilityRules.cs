namespace PacaRent.Core.Rules;

/// <summary>Status ketersediaan talent. 0 Available, 1 Busy, 2 TemporarilyUnavailable.</summary>
public static class AvailabilityRules
{
    public const int Available = 0;
    public const int Busy = 1;
    public const int TemporarilyUnavailable = 2;

    public static bool IsValid(int s) => s is >= 0 and <= 2;

    public static string ApiName(int s) => s switch
    {
        Busy => "busy",
        TemporarilyUnavailable => "temporarily_unavailable",
        _ => "available",
    };

    /// <summary>Menerima request baru hanya jika Available, atau jeda sudah lewat.</summary>
    public static bool AcceptsRequests(int status, DateTime? pausedUntil, DateTime nowUtc)
    {
        if (status == Available) return true;
        return pausedUntil is { } until && until <= nowUtc;
    }
}
