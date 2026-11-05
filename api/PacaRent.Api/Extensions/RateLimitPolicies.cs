namespace PacaRent.Api.Extensions;

/// <summary>Named rate-limit policies (configured in Program.cs, partitioned per client IP).</summary>
public static class RateLimitPolicies
{
    /// <summary>login / register / refresh — 20 req/min per IP.</summary>
    public const string Auth = "auth";

    /// <summary>OTP verify/resend — 5 req/min per IP (6-digit codes are brute-forceable otherwise).</summary>
    public const string Otp = "otp";

    /// <summary>User-generated writes (chat, reports, reviews) — 60 req/min per IP.</summary>
    public const string Write = "write";
}
