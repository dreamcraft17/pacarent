namespace PacaRent.Api.Extensions;

/// <summary>
/// Named rate-limit policies (configured in Program.cs). Anonymous policies partition per client IP;
/// logged-in policies partition per user id (falling back to IP). The global limiter
/// (300 req/min) still applies on top of any named policy.
/// </summary>
public static class RateLimitPolicies
{
    /// <summary>login / register / refresh — 20 req/min per IP.</summary>
    public const string Auth = "auth";

    /// <summary>OTP verify/resend — 5 req/min per IP (6-digit codes are brute-forceable otherwise).</summary>
    public const string Otp = "otp";

    /// <summary>Public partner search/detail — 120 req/min (anti-scraping, still roomy for filter changes).</summary>
    public const string Search = "search";

    /// <summary>User-generated writes (booking, chat, reports, reviews, profile) — 60 req/min per user.</summary>
    public const string Write = "write";

    /// <summary>Checkout / payment sync — 10 req/min per user (each call can hit DOKU).</summary>
    public const string Payment = "payment";

    /// <summary>File uploads (profile photo, KTP/selfie) — 10 per 10 min per user.</summary>
    public const string Upload = "upload";

    /// <summary>Data export / account deletion — 5 per hour per user.</summary>
    public const string Sensitive = "sensitive";
}
