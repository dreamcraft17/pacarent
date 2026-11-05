using System.Net.Mail;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PacaRent.Api.Extensions;
using PacaRent.Api.Models;
using PacaRent.Core.Auth;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Core.Options;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Controllers;

[Route("api/v1/auth")]
public class AuthController(
    PacaRentDbContext db,
    IOtpService otp,
    ITokenService tokens,
    IAuditService audit,
    IOptions<JwtSettings> jwtOptions,
    IOptionsMonitor<PacaRentSettings> pacaRentOptions,
    IWebHostEnvironment env) : ApiControllerBase
{
    // Verified against when the login doesn't exist, so response time doesn't reveal which accounts exist.
    private static readonly Lazy<string> DummyHash = new(() => BCrypt.Net.BCrypt.HashPassword("timing-equalizer-not-a-real-password"));

    [HttpPost("register")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Register([FromBody] AuthRegisterRequest req, CancellationToken ct)
    {
        if (!req.TermsAccepted)
        {
            return BadRequest(new ApiError("terms_required", "Anda harus menyetujui Syarat & Ketentuan."));
        }

        var normalizedEmail = NormalizeEmail(req.Email);
        var normalizedPhone = NormalizePhone(req.Phone);
        if (normalizedEmail is null && normalizedPhone is null)
        {
            return BadRequest(new ApiError("contact_required", "Email atau nomor HP wajib diisi."));
        }

        if (!string.IsNullOrWhiteSpace(req.Email) && normalizedEmail is null)
        {
            return BadRequest(new ApiError("email_invalid", "Format email tidak valid."));
        }

        if (!string.IsNullOrWhiteSpace(req.Phone) && normalizedPhone is null)
        {
            return BadRequest(new ApiError("phone_invalid", "Nomor HP tidak valid."));
        }

        if (!BusinessRules.IsAdult(req.BirthDate))
        {
            return BadRequest(new ApiError("underage", "Usia minimal 18 tahun."));
        }

        if (!BusinessRules.IsValidPassword(req.Password))
        {
            return BadRequest(new ApiError("password_too_short",
                $"Password {BusinessRules.MinPasswordLength}–{BusinessRules.MaxPasswordLength} karakter."));
        }

        if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.City))
        {
            return BadRequest(new ApiError("profile_required", "Nama dan kota wajib diisi."));
        }

        if (await db.Users.AnyAsync(u =>
                (normalizedEmail != null && u.Email == normalizedEmail) ||
                (normalizedPhone != null && u.Phone == normalizedPhone), ct))
        {
            return Conflict(new ApiError("exists", "Akun sudah terdaftar."));
        }

        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = normalizedEmail,
            Phone = normalizedPhone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            Role = UserRole.User,
            TermsAccepted = true,
            TermsAcceptedAt = DateTime.UtcNow,
            Profile = new UserProfile
            {
                UserId = userId,
                FullName = req.FullName.Trim(),
                BirthDate = req.BirthDate,
                Gender = req.Gender,
                City = req.City.Trim()
            }
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(userId, "register", "user", userId.ToString(), null, ct);

        if (!RequiresOtp(user))
        {
            var tokenResponse = await IssueSessionAsync(user, ct);
            await audit.LogAsync(userId, "login", "user", userId.ToString(), null, ct);
            return Ok(tokenResponse);
        }

        var destination = OtpDestination(user)!;
        await otp.IssueAsync(destination, ct);
        return Ok(new { message = "Registrasi berhasil. Masukkan kode OTP yang dikirim.", destination, requiresOtp = true });
    }

    /// <summary>Verifies the contact and logs the user in (returns the same body as /login).</summary>
    [HttpPost("verify-otp")]
    [EnableRateLimiting(RateLimitPolicies.Otp)]
    public async Task<IActionResult> VerifyOtp([FromBody] AuthVerifyOtpRequest req, CancellationToken ct)
    {
        var destination = OtpService.Normalize(req.Destination);
        if (!await otp.VerifyAsync(destination, req.Code, ct))
        {
            return BadRequest(new ApiError("otp_invalid", "OTP tidak valid atau kedaluwarsa."));
        }

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == destination || u.Phone == destination, ct);
        if (user is null || user.Status != UserStatus.Active)
        {
            return BadRequest(new ApiError("otp_invalid", "OTP tidak valid atau kedaluwarsa."));
        }

        user.ContactVerifiedAt ??= DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await audit.LogAsync(user.Id, "verify_contact", "user", user.Id.ToString(), null, ct);

        var tokenResponse = await IssueSessionAsync(user, ct);
        await audit.LogAsync(user.Id, "login", "user", user.Id.ToString(), null, ct);
        return Ok(tokenResponse);
    }

    /// <summary>Always 202 — doesn't reveal whether the destination belongs to an account.</summary>
    [HttpPost("resend-otp")]
    [EnableRateLimiting(RateLimitPolicies.Otp)]
    public async Task<IActionResult> ResendOtp([FromBody] AuthResendOtpRequest req, CancellationToken ct)
    {
        var destination = OtpService.Normalize(req.Destination);
        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == destination || u.Phone == destination, ct);
        if (user is not null && user.Status == UserStatus.Active && user.ContactVerifiedAt is null)
        {
            await otp.IssueAsync(destination, ct);
        }

        return Accepted(new { message = "Kalau akunnya ada, kode OTP baru sudah dikirim." });
    }

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Login([FromBody] AuthLoginRequest req, CancellationToken ct)
    {
        var login = req.Login.Trim().ToLowerInvariant();
        var phoneLogin = NormalizePhone(req.Login);
        var user = await db.Users.Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Email == login || u.Phone == login || (phoneLogin != null && u.Phone == phoneLogin), ct);
        if (user is null)
        {
            BCrypt.Net.BCrypt.Verify(req.Password, DummyHash.Value);
            return Unauthorized(new ApiError("invalid_credentials", "Login gagal."));
        }

        if (user.LoginLockedUntil is not null && user.LoginLockedUntil > DateTime.UtcNow)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests,
                new ApiError("locked", "Akun terkunci sementara. Coba lagi nanti."));
        }

        if (!BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= BusinessRules.MaxFailedLogins)
            {
                user.LoginLockedUntil = DateTime.UtcNow.AddMinutes(BusinessRules.LoginLockMinutes);
                user.FailedLoginAttempts = 0;
            }

            await db.SaveChangesAsync(ct);
            return Unauthorized(new ApiError("invalid_credentials", "Login gagal."));
        }

        // Status is only revealed to someone who knows the password.
        if (user.Status == UserStatus.Blocked)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiError("blocked", "Akun diblokir."));
        }

        user.FailedLoginAttempts = 0;
        user.LoginLockedUntil = null;
        await db.SaveChangesAsync(ct);

        if (RequiresOtp(user))
        {
            var destination = OtpDestination(user)!;
            await otp.IssueAsync(destination, ct);
            return StatusCode(StatusCodes.Status403Forbidden, new ApiError(
                "contact_unverified",
                "Verifikasi dulu ya — kode OTP baru sudah dikirim.",
                new { destination }));
        }

        var tokenResponse = await IssueSessionAsync(user, ct);
        await audit.LogAsync(user.Id, "login", "user", user.Id.ToString(), null, ct);
        return Ok(tokenResponse);
    }

    /// <summary>
    /// Rotates the refresh token (old one revoked, new one issued). Presenting an already-revoked
    /// token means it leaked: every session of that user is revoked.
    /// </summary>
    [HttpPost("refresh")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<IActionResult> Refresh(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AuthRefreshRequest? req,
        CancellationToken ct)
    {
        var plain = req?.RefreshToken;
        if (string.IsNullOrWhiteSpace(plain))
        {
            Request.Cookies.TryGetValue(AuthCookies.RefreshToken, out plain);
        }

        if (string.IsNullOrWhiteSpace(plain))
        {
            return Unauthorized(new ApiError("invalid_refresh", "Refresh token tidak valid."));
        }

        var now = DateTime.UtcNow;
        var hash = tokens.HashToken(plain);
        var stored = await db.RefreshTokens.Include(r => r.User).FirstOrDefaultAsync(r => r.TokenHash == hash, ct);
        if (stored is null || stored.ExpiresAt <= now)
        {
            AuthSessionCookies.Clear(Response, env);
            return Unauthorized(new ApiError("invalid_refresh", "Refresh token tidak valid."));
        }

        if (stored.RevokedAt is not null)
        {
            await db.RevokeAllRefreshTokensAsync(stored.UserId, now, ct);
            await db.SaveChangesAsync(ct);
            await audit.LogAsync(stored.UserId, "refresh_token_reuse", "user", stored.UserId.ToString(), null, ct);
            AuthSessionCookies.Clear(Response, env);
            return Unauthorized(new ApiError("invalid_refresh", "Sesi berakhir. Silakan login lagi."));
        }

        if (stored.User.Status != UserStatus.Active)
        {
            stored.RevokedAt = now;
            await db.SaveChangesAsync(ct);
            AuthSessionCookies.Clear(Response, env);
            return Unauthorized(new ApiError("account_inactive", "Akun tidak aktif."));
        }

        stored.RevokedAt = now;
        var tokenResponse = await IssueSessionAsync(stored.User, ct);
        return Ok(tokenResponse);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AuthRefreshRequest? req,
        CancellationToken ct)
    {
        var plain = req?.RefreshToken;
        if (string.IsNullOrWhiteSpace(plain))
        {
            Request.Cookies.TryGetValue(AuthCookies.RefreshToken, out plain);
        }

        if (!string.IsNullOrWhiteSpace(plain))
        {
            var hash = tokens.HashToken(plain);
            var stored = await db.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == hash && r.RevokedAt == null, ct);
            if (stored is not null)
            {
                stored.RevokedAt = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
            }
        }

        AuthSessionCookies.Clear(Response, env);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        var user = await db.Users.AsNoTracking()
            .Include(u => u.Profile)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            return NotFoundError("user_not_found", "Akun tidak ditemukan.");
        }

        return Ok(user.ToMeResponse());
    }

    private bool RequiresOtp(User user) =>
        !pacaRentOptions.CurrentValue.SkipRegistrationOtp
        && user.ContactVerifiedAt is null
        // Only email OTP can actually be delivered today (no SMS provider). Gating phone-only
        // accounts would lock them out with no way to verify.
        && user.Email is not null;

    private static string? OtpDestination(User user) => user.Email;

    private async Task<TokenResponse> IssueSessionAsync(User user, CancellationToken ct)
    {
        var (access, expires) = tokens.CreateAccessToken(user);
        var refreshPlain = tokens.GenerateRefreshTokenPlain();
        var refreshExpires = DateTime.UtcNow.AddDays(jwtOptions.Value.RefreshTokenDays);
        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokens.HashToken(refreshPlain),
            ExpiresAt = refreshExpires
        });
        await db.SaveChangesAsync(ct);
        AuthSessionCookies.Set(Response, env, access, expires, refreshPlain, refreshExpires);
        return new TokenResponse(access, expires, refreshPlain, user.Id, user.Role.ToString());
    }

    private static string? NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        var trimmed = email.Trim().ToLowerInvariant();
        return MailAddress.TryCreate(trimmed, out var parsed) && parsed.Address == trimmed ? trimmed : null;
    }

    /// <summary>Keeps a leading '+' and digits only; 8–15 digits (E.164 range).</summary>
    private static string? NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return null;
        var trimmed = phone.Trim();
        var digits = new string(trimmed.Where(char.IsDigit).ToArray());
        if (digits.Length is < 8 or > 15) return null;
        return trimmed.StartsWith('+') ? "+" + digits : digits;
    }
}
