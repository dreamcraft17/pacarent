namespace PacaRent.Core.Options;

public class PacaRentSettings
{
    public const string SectionName = "PacaRent";

    public decimal PlatformFeePercent { get; set; } = 15m;
    public string DocumentStoragePath { get; set; } = "./data/documents";
    public string DocumentEncryptionKey { get; set; } = "";
    public string EmergencyHelpUrl { get; set; } = "tel:112";
    public string EmergencyHelpLabel { get; set; } = "Hubungi 112 (Darurat)";

    /// <summary>Lewati OTP setelah daftar (testing/MVP). Matikan saat SMS/email OTP siap.</summary>
    public bool SkipRegistrationOtp { get; set; } = true;

    /// <summary>Rilis awal: tidak wajib bayar via DOKU; setelah mitra terima → langsung siap jalan.</summary>
    public bool SkipBookingPayment { get; set; } = true;

    /// <summary>
    /// Early Access: satu sumber kebenaran untuk web + admin. Selama true, semua checkout
    /// membership/boost tetap mati dan UI menampilkan label Early Access.
    /// </summary>
    public bool EarlyAccessEnabled { get; set; } = true;

    /// <summary>
    /// Kill switch endpoint pembayaran booking lama (checkout, webhook, release, refund).
    /// PacaRent tidak memproses pembayaran antar pengguna, jadi default false dan
    /// sebaiknya tidak pernah dinyalakan di produksi. Data historis tetap utuh.
    /// </summary>
    public bool LegacyBookingPaymentsEnabled { get; set; }

    /// <summary>Checkout membership milik platform (Plus/Pro/Talent Pro). Mati sampai aktivasi disetujui.</summary>
    public bool MembershipCheckoutEnabled { get; set; }

    /// <summary>Checkout Profile Boost milik platform. Mati sampai aktivasi disetujui.</summary>
    public bool BoostCheckoutEnabled { get; set; }

    /// <summary>Open Date Request (talent membuka slot, customer mengajukan). Feature flag, default mati.</summary>
    public bool OpenDateRequestEnabled { get; set; }

    /// <summary>Galeri foto talent.</summary>
    public bool GalleryEnabled { get; set; } = true;

    /// <summary>Rekomendasi sederhana (berdasarkan favorit/terakhir dilihat). Default mati sampai ada data.</summary>
    public bool RecommendationsEnabled { get; set; }

    /// <summary>Analytics produk first-party (tanpa pihak ketiga).</summary>
    public bool ProductAnalyticsEnabled { get; set; } = true;

    /// <summary>Kota yang dilayani. Mudah diperluas tanpa deploy ulang lewat override file.</summary>
    /// <summary>Harga paket membership milik platform (IDR/bulan), per nama tier. Kosong = belum diumumkan.</summary>
    public Dictionary<string, decimal> PlanPricesIdr { get; set; } = new();

    public string[] ServedRegions { get; set; } = ["Jakarta", "Bogor", "Depok", "Tangerang", "Bekasi"];
}

public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = "";
    public string Issuer { get; set; } = "pacarent";
    public string Audience { get; set; } = "pacarent-web";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}

public class DokuSettings
{
    public const string SectionName = "Doku";

    /// <summary>Dev-only: mock checkout + webhook tanpa call DOKU.</summary>
    public bool UseSandboxMock { get; set; } = true;

    /// <summary>Sama seperti DOKU_IS_PRODUCTION di dnPeople.</summary>
    public bool IsProduction { get; set; }

    public string ClientId { get; set; } = "";
    public string SecretKey { get; set; } = "";
    public string WebhookSecret { get; set; } = "";

    /// <summary>Public API base (tanpa trailing slash), untuk default webhook URL.</summary>
    public string ApiPublicUrl { get; set; } = "";

    /// <summary>Override penuh — e.g. https://api.pacarent.dntech.id/api/payments/webhook/doku</summary>
    public string? NotificationUrl { get; set; }

    /// <summary>Redirect setelah bayar di halaman DOKU — e.g. https://pacarent.vercel.app/bookings</summary>
    public string WebCallbackUrl { get; set; } = "http://localhost:5173/bookings";

    /// <summary>Optional — kosong = channel aktif di DOKU Back Office (recommended).</summary>
    public string? PaymentMethodTypes { get; set; }
}

public class SmtpSettings
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 25;
    public string From { get; set; } = "noreply@pacarent.local";
    public string? User { get; set; }
    public string? Password { get; set; }
    public bool UseMock { get; set; } = true;
}
