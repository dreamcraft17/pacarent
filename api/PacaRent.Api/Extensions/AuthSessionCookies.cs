using PacaRent.Core.Auth;

namespace PacaRent.Api.Extensions;

/// <summary>
/// Access + refresh tokens as httpOnly cookies. Production: SPA and API are different
/// origins → SameSite=None + Secure. Development: the Vite proxy makes it same-origin,
/// and SameSite=None without Secure would be rejected, so Lax over plain HTTP.
/// The refresh cookie is scoped to /api so it isn't sent with static asset requests.
/// </summary>
public static class AuthSessionCookies
{
    public static void Set(
        HttpResponse response,
        IWebHostEnvironment env,
        string accessToken,
        DateTimeOffset accessExpires,
        string refreshToken,
        DateTimeOffset refreshExpires)
    {
        response.Cookies.Append(AuthCookies.AccessToken, accessToken, Options(env, "/", accessExpires));
        response.Cookies.Append(AuthCookies.RefreshToken, refreshToken, Options(env, AuthCookies.RefreshTokenPath, refreshExpires));
    }

    public static void Clear(HttpResponse response, IWebHostEnvironment env)
    {
        response.Cookies.Delete(AuthCookies.AccessToken, Options(env, "/", null));
        response.Cookies.Delete(AuthCookies.RefreshToken, Options(env, AuthCookies.RefreshTokenPath, null));
    }

    private static CookieOptions Options(IWebHostEnvironment env, string path, DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = !env.IsDevelopment(),
        SameSite = env.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.None,
        Expires = expires,
        Path = path,
    };
}
