using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PacaRent.Api.Background;
using PacaRent.Api.Extensions;
using PacaRent.Api.Models;
using PacaRent.Core.Enums;
using PacaRent.Core.Options;
using PacaRent.Core.Support;
using PacaRent.Infra;
using PacaRent.Infra.Data;

var builder = WebApplication.CreateBuilder(args);

// Admin-managed runtime toggles (PacaRent:SkipRegistrationOtp / SkipBookingPayment) —
// written by PlatformSettingsService, reloaded live, and takes precedence over
// appsettings.json/env vars so an admin can flip them without a redeploy.
var settingsOverridePath = builder.Configuration["PacaRent:SettingsOverridePath"] ?? "./data/platform-settings.json";
var settingsOverrideFullPath = Path.IsPathRooted(settingsOverridePath)
    ? settingsOverridePath
    : Path.Combine(builder.Environment.ContentRootPath, settingsOverridePath);
// The file must exist before the config source is built, or the file-system
// watcher behind reloadOnChange can miss the file's first creation on some
// platforms and never reload after that.
Directory.CreateDirectory(Path.GetDirectoryName(settingsOverrideFullPath)!);
if (!File.Exists(settingsOverrideFullPath))
{
    File.WriteAllText(settingsOverrideFullPath, "{}");
}
builder.Configuration.AddJsonFile(settingsOverridePath, optional: true, reloadOnChange: true);
// PlatformSettingsService calls Reload() explicitly after writing the override
// file above — IConfigurationRoot isn't registered in DI by default.
builder.Services.AddSingleton<IConfigurationRoot>(builder.Configuration);

// ── Startup guards ───────────────────────────────────────────────────────────
var pacaRentSection = builder.Configuration.GetSection(PacaRentSettings.SectionName).Get<PacaRentSettings>() ?? new PacaRentSettings();
if (builder.Environment.IsProduction() && string.IsNullOrWhiteSpace(pacaRentSection.DocumentEncryptionKey))
{
    throw new InvalidOperationException(
        "PacaRent:DocumentEncryptionKey (PacaRent__DocumentEncryptionKey) must be set in production. " +
        "Refusing to start with the hardcoded dev key — partner verification documents would be " +
        "encrypted with a key anyone reading the source code already knows.");
}

var jwt = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
if (builder.Environment.IsProduction() && (string.IsNullOrWhiteSpace(jwt.Secret) || jwt.Secret.Length < 32))
{
    throw new InvalidOperationException(
        "Jwt:Secret (Jwt__Secret) must be set (min. 32 chars) in production. Refusing to start with the hardcoded dev secret.");
}

var dokuSection = builder.Configuration.GetSection(DokuSettings.SectionName).Get<DokuSettings>() ?? new DokuSettings();
var smtpSection = builder.Configuration.GetSection(SmtpSettings.SectionName).Get<SmtpSettings>() ?? new SmtpSettings();
ProductionStartupGuard.Assert(builder.Environment.IsProduction(), pacaRentSection, dokuSection, smtpSection);

var secret = string.IsNullOrWhiteSpace(jwt.Secret)
    ? "dev-only-jwt-secret-min-32-characters-long!!"
    : jwt.Secret;

// ── Services ─────────────────────────────────────────────────────────────────
builder.Services.AddPacaRentInfrastructure(builder.Configuration);
builder.Services
    .AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    })
    .ConfigureApiBehaviorOptions(o =>
    {
        // Model-validation failures use the same ApiError shape as every other error.
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var errors = ctx.ModelState
                .Where(kv => kv.Value?.Errors.Count > 0)
                .ToDictionary(
                    kv => string.IsNullOrEmpty(kv.Key) ? "body" : char.ToLowerInvariant(kv.Key[0]) + kv.Key[1..],
                    kv => kv.Value!.Errors.Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Nilai tidak valid." : e.ErrorMessage).ToArray());
            return new BadRequestObjectResult(new ApiError("validation_error", "Data yang dikirim belum valid.", errors));
        };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "PacaRent API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "JWT Bearer token (browser clients use the httpOnly cookie instead)",
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddHostedService<PacaRentBackgroundService>();
builder.Services.AddHostedService<EmailDispatcher>();
builder.Services.AddHealthChecks();

// Behind nginx on 127.0.0.1: trust X-Forwarded-For/Proto from loopback only (the default
// KnownProxies), so rate limiting partitions by the real client IP and cookies see https.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            RoleClaimType = ClaimTypes.Role,
            ClockSkew = TimeSpan.FromMinutes(1),
        };
        options.Events = new JwtBearerEvents
        {
            // Prefer the httpOnly cookie; fall back to an Authorization header for
            // any non-browser client that still wants to send a Bearer token.
            OnMessageReceived = context =>
            {
                if (string.IsNullOrEmpty(context.Token) &&
                    context.Request.Cookies.TryGetValue(PacaRent.Core.Auth.AuthCookies.AccessToken, out var cookieToken))
                {
                    context.Token = cookieToken;
                }
                return Task.CompletedTask;
            },
            // A token stays cryptographically valid until it expires, so check the account on
            // every request: blocked/deleted users are cut off immediately, and the role claim is
            // replaced with the current DB role (a user who became a partner mid-session).
            OnTokenValidated = async context =>
            {
                var userId = context.Principal.GetUserId();
                if (userId is null)
                {
                    context.Fail("missing_sub");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<PacaRentDbContext>();
                var account = await db.Users.AsNoTracking()
                    .Where(u => u.Id == userId)
                    .Select(u => new { u.Status, u.Role })
                    .FirstOrDefaultAsync(context.HttpContext.RequestAborted);
                if (account is null || account.Status != UserStatus.Active)
                {
                    context.Fail("account_inactive");
                    return;
                }

                if (context.Principal?.Identity is ClaimsIdentity identity)
                {
                    foreach (var claim in identity.FindAll(ClaimTypes.Role).ToList())
                    {
                        identity.RemoveClaim(claim);
                    }

                    identity.AddClaim(new Claim(ClaimTypes.Role, account.Role.ToString()));
                }
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new ApiError("unauthorized", "Silakan login dulu."));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new ApiError("forbidden", "Kamu tidak punya akses ke fitur ini."));
            },
        };
    });
builder.Services.AddAuthorization();

// Partition keys. Anonymous traffic (login, OTP, public browse) is keyed by client IP. Logged-in
// traffic is keyed by user id instead: Indonesian mobile carriers put many subscribers behind one
// CGNAT IP, so an IP-only bucket lets one heavy user throttle strangers on the same carrier.
static string IpKey(HttpContext ctx) => "ip:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown");
static string UserOrIpKey(HttpContext ctx) =>
    ctx.GetUserId() is { } userId ? "user:" + userId.ToString("N") : IpKey(ctx);

static RateLimitPartition<string> FixedWindow(string key, int permits, TimeSpan window) =>
    RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
    {
        Window = window,
        PermitLimit = permits,
        QueueLimit = 0,
    });

builder.Services.AddRateLimiter(options =>
{
    var minute = TimeSpan.FromMinutes(1);

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        FixedWindow(UserOrIpKey(ctx), 300, minute));

    // Anonymous / pre-login: always per IP (there is no user yet).
    options.AddPolicy(RateLimitPolicies.Auth, ctx => FixedWindow(IpKey(ctx), 20, minute));
    options.AddPolicy(RateLimitPolicies.Otp, ctx => FixedWindow(IpKey(ctx), 5, minute));
    options.AddPolicy(RateLimitPolicies.Search, ctx => FixedWindow(UserOrIpKey(ctx), 120, minute));

    // Logged-in actions: per user.
    options.AddPolicy(RateLimitPolicies.Write, ctx => FixedWindow(UserOrIpKey(ctx), 60, minute));
    options.AddPolicy(RateLimitPolicies.Payment, ctx => FixedWindow(UserOrIpKey(ctx), 10, minute));
    options.AddPolicy(RateLimitPolicies.Upload, ctx => FixedWindow(UserOrIpKey(ctx), 10, TimeSpan.FromMinutes(10)));
    options.AddPolicy(RateLimitPolicies.Sensitive, ctx => FixedWindow(UserOrIpKey(ctx), 5, TimeSpan.FromHours(1)));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, ct) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
        }

        await context.HttpContext.Response.WriteAsJsonAsync(
            new ApiError("rate_limited", "Terlalu banyak percobaan. Tunggu sebentar ya."), ct);
    };
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:5173" };
builder.Services.AddCors(options =>
{
    // AllowCredentials is required for the browser to send/accept the httpOnly
    // auth cookie cross-origin — only valid together with a specific origin
    // allowlist (never AllowAnyOrigin), which is already the case above.
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithExposedHeaders("X-Total-Count", "Retry-After", "Deprecation"));
});

// ── Pipeline ─────────────────────────────────────────────────────────────────
var app = builder.Build();

app.UseForwardedHeaders();

// Unhandled exceptions → ApiError 500 (no stack traces to clients).
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var feature = context.Features.Get<IExceptionHandlerFeature>();
    if (feature?.Error is not null)
    {
        context.RequestServices.GetRequiredService<ILogger<Program>>()
            .LogError(feature.Error, "Unhandled exception on {Path}", context.Request.Path);
    }

    context.Response.StatusCode = feature?.Error is OperationCanceledException
        ? 499
        : StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new ApiError("internal_error", "Ada kendala di server. Coba lagi sebentar."));
}));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}

// Versioning: canonical routes live under /api/v1. Unversioned /api/* (what the web app,
// stored photo URLs and the DOKU webhook used before) is rewritten to v1 and marked deprecated.
app.Use((context, next) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/api", out var rest) && !rest.StartsWithSegments("/v1"))
    {
        context.Items[ApiVersioning.OriginalPathKey] = path.Value;
        context.Request.Path = ApiVersioning.Prefix + rest;
        context.Response.Headers["Deprecation"] = "true";
    }

    return next();
});

app.Use((context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "no-referrer";
    return next();
});

app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health").DisableRateLimiting();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PacaRentDbContext>();
    var useInMemory = app.Configuration.GetValue<bool>("Database:UseInMemory");
    if (useInMemory)
    {
        await db.Database.EnsureCreatedAsync();
    }
    else
    {
        await db.Database.MigrateAsync();
    }

    await DataSeeder.SeedAsync(db);
    if (useInMemory)
    {
        await DemoDataSeeder.SeedDemoPartnerAsync(db);
    }
}

app.Run();

public partial class Program;
