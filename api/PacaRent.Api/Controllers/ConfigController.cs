using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PacaRent.Core.Options;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Controllers;

[Route("api/v1/config")]
[AllowAnonymous]
public class ConfigController(
    IOptionsMonitor<PacaRentSettings> settings,
    IOptions<DokuSettings> dokuOptions,
    DokuCheckoutClient doku) : ApiControllerBase
{
    [HttpGet("public")]
    public IActionResult PublicConfig()
    {
        var dokuCfg = dokuOptions.Value;
        var s = settings.CurrentValue;
        return Ok(new
        {
            emergencyHelpUrl = s.EmergencyHelpUrl,
            emergencyHelpLabel = s.EmergencyHelpLabel,
            termsSummary = "PacaRent membantu kamu menemukan teman, ngobrol, dan atur janji temu. Kami tidak memproses pembayaran antar pengguna.",
            earlyAccess = s.EarlyAccessEnabled,
            // Pembayaran antar pengguna tidak pernah ada. Field lama dipertahankan sebagai false
            // supaya klien lama tidak rusak.
            skipBookingPayment = true,
            paymentsEnabled = false,
            paymentUseMock = dokuCfg.UseSandboxMock,
            paymentProvider = "doku",
            dokuConfigured = doku.IsConfigured || dokuCfg.UseSandboxMock,
            membershipEnabled = true,
            membershipCheckoutEnabled = s.MembershipCheckoutEnabled && !s.EarlyAccessEnabled,
            boostCheckoutEnabled = s.BoostCheckoutEnabled && !s.EarlyAccessEnabled,
            membershipUseMock = dokuCfg.UseSandboxMock,
            features = new
            {
                openDateRequest = s.OpenDateRequestEnabled,
                gallery = s.GalleryEnabled,
                recommendations = s.RecommendationsEnabled,
                productAnalytics = s.ProductAnalyticsEnabled,
            },
            regions = s.ServedRegions,
        });
    }
}
