using PacaRent.Core.Options;
using PacaRent.Core.Support;

namespace PacaRent.Tests;

public class ProductionStartupGuardTests
{
    [Fact]
    public void Development_skips_all_checks()
    {
        ProductionStartupGuard.Assert(
            isProduction: false,
            new PacaRentSettings { SkipRegistrationOtp = true, SkipBookingPayment = true },
            new DokuSettings { UseSandboxMock = true },
            new SmtpSettings { UseMock = true });
    }

    /// <summary>Early-release toggles are legitimate in production (api.env.example ships them on,
    /// admins flip them live) — the guard must not crash-loop the API over them.</summary>
    [Fact]
    public void Production_allows_early_release_toggles()
    {
        ProductionStartupGuard.Assert(
            isProduction: true,
            new PacaRentSettings { SkipRegistrationOtp = true, SkipBookingPayment = true },
            new DokuSettings { UseSandboxMock = false },
            new SmtpSettings { UseMock = false });
    }

    [Fact]
    public void Production_rejects_doku_sandbox_mock()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            ProductionStartupGuard.Assert(
                isProduction: true,
                new PacaRentSettings(),
                new DokuSettings { UseSandboxMock = true },
                new SmtpSettings { UseMock = false }));

        Assert.Contains("UseSandboxMock", ex.Message);
    }

    [Fact]
    public void Production_rejects_smtp_mock()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            ProductionStartupGuard.Assert(
                isProduction: true,
                new PacaRentSettings(),
                new DokuSettings { UseSandboxMock = false },
                new SmtpSettings { UseMock = true }));

        Assert.Contains("Smtp:UseMock", ex.Message);
    }

    [Fact]
    public void Production_accepts_real_flow_flags()
    {
        ProductionStartupGuard.Assert(
            isProduction: true,
            new PacaRentSettings { SkipRegistrationOtp = false, SkipBookingPayment = false },
            new DokuSettings { UseSandboxMock = false },
            new SmtpSettings { UseMock = false });
    }
}
