using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PacaRent.Core.Entities;
using PacaRent.Core.Options;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;

namespace PacaRent.Infra.Services;

public interface IOtpService
{
    Task<string> IssueAsync(string destination, CancellationToken ct = default);
    Task<bool> VerifyAsync(string destination, string code, CancellationToken ct = default);
}

public class OtpService(
    PacaRentDbContext db,
    IEmailQueue emailQueue,
    IOptions<SmtpSettings> smtpOptions,
    ILogger<OtpService> logger) : IOtpService
{
    public static string Normalize(string destination) => destination.Trim().ToLowerInvariant();

    public async Task<string> IssueAsync(string destination, CancellationToken ct = default)
    {
        var dest = Normalize(destination);
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        // Only the newest challenge is ever valid — invalidate older ones.
        var older = await db.OtpChallenges.Where(o => o.Destination == dest && !o.Used).ToListAsync(ct);
        foreach (var o in older) o.Used = true;

        db.OtpChallenges.Add(new OtpChallenge
        {
            Id = Guid.NewGuid(),
            Destination = dest,
            CodeHash = Hash(dest, code),
            ExpiresAt = DateTime.UtcNow.AddMinutes(BusinessRules.OtpExpiryMinutes)
        });
        await db.SaveChangesAsync(ct);

        if (smtpOptions.Value.UseMock)
        {
            // Mock mode only (dev) — never log OTP codes when real delivery is configured.
            logger.LogInformation("[OTP mock] destination={Destination} code={Code}", dest, code);
        }

        if (dest.Contains('@'))
        {
            emailQueue.Enqueue(new EmailMessage(
                dest,
                "Kode verifikasi PacaRent",
                $"Kode verifikasi kamu: {code}. Berlaku {BusinessRules.OtpExpiryMinutes} menit. Jangan bagikan ke siapa pun."));
        }
        else
        {
            logger.LogWarning("OTP for phone destination requested but no SMS provider is configured.");
        }

        return code;
    }

    public async Task<bool> VerifyAsync(string destination, string code, CancellationToken ct = default)
    {
        var dest = Normalize(destination);
        var challenge = await db.OtpChallenges
            .Where(o => o.Destination == dest && !o.Used && o.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (challenge is null)
        {
            return false;
        }

        var expected = Convert.FromHexString(challenge.CodeHash);
        var actual = Convert.FromHexString(Hash(dest, (code ?? "").Trim()));
        if (!CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            challenge.FailedAttempts++;
            if (challenge.FailedAttempts >= BusinessRules.OtpMaxAttempts)
            {
                challenge.Used = true; // burn it — user must request a new code
            }

            await db.SaveChangesAsync(ct);
            return false;
        }

        challenge.Used = true;
        await db.SaveChangesAsync(ct);
        return true;
    }

    // Destination is mixed in so identical codes for different users hash differently.
    private static string Hash(string destination, string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{destination}:{code}")));
}
