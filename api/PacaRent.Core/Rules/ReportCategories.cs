namespace PacaRent.Core.Rules;

/// <summary>Kategori laporan yang diterima. Validasi di backend, bukan hanya dropdown UI.</summary>
public static class ReportCategories
{
    public static readonly string[] All =
    {
        "harassment", "fake_profile", "underage", "inappropriate_content",
        "scam_or_payment_request", "unsafe_behavior", "spam", "other"
    };

    public static bool IsValid(string? c) => c != null && Array.IndexOf(All, c) >= 0;
}
