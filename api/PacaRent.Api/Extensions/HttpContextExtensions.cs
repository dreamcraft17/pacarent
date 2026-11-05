using System.Security.Claims;

namespace PacaRent.Api.Extensions;

public static class HttpContextExtensions
{
    public static Guid? GetUserId(this HttpContext ctx) => ctx.User.GetUserId();

    public static Guid? GetUserId(this ClaimsPrincipal? principal)
    {
        if (principal is null) return null;
        var sub = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? principal.FindFirstValue(ClaimTypes.Name)
                  ?? principal.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : null;
    }
}

public static class ApiVersioning
{
    public const string Prefix = "/api/v1";

    /// <summary>HttpContext.Items key holding the path the client actually called, before the
    /// legacy <c>/api/*</c> → <c>/api/v1/*</c> rewrite (needed for DOKU signature verification).</summary>
    public const string OriginalPathKey = "PacaRent.OriginalPath";
}
