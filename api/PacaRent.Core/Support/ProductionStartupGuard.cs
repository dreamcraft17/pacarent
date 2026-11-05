using PacaRent.Core.Options;

namespace PacaRent.Core.Support;

/// <summary>
/// Refuses to boot production with infrastructure mocks enabled.
///
/// SkipRegistrationOtp / SkipBookingPayment are deliberately NOT checked: they are
/// product toggles for the early release, set in deploy/scripts/api.env.example and
/// flipped live by an admin (PlatformSettingsService). Guarding them here would make
/// the API crash-loop on the next restart after an admin turns one on.
/// </summary>
public static class ProductionStartupGuard
{
    public static void Assert(bool isProduction, PacaRentSettings pacaRent, DokuSettings doku, SmtpSettings smtp)
    {
        if (!isProduction)
        {
            return;
        }

        if (doku.UseSandboxMock)
        {
            throw new InvalidOperationException(
                "Doku:UseSandboxMock must be false in production. Mock checkout and the mock " +
                "/payments/mock/complete endpoints would let anyone mark bookings as paid.");
        }

        if (smtp.UseMock)
        {
            throw new InvalidOperationException(
                "Smtp:UseMock must be false in production. Configure transactional SMTP for OTP.");
        }
    }
}
