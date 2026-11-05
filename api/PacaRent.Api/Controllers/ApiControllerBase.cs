using Microsoft.AspNetCore.Mvc;
using PacaRent.Api.Extensions;
using PacaRent.Api.Models;

namespace PacaRent.Api.Controllers;

/// <summary>
/// Common helpers so every error response carries an <see cref="ApiError"/> body
/// (bare <c>NotFound()</c> / <c>Forbid()</c> returned empty bodies before).
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;

    protected Guid? CurrentUserId => HttpContext.GetUserId();

    protected ObjectResult UnauthorizedError() =>
        Unauthorized(new ApiError("unauthorized", "Silakan login dulu."));

    protected ObjectResult ForbiddenError(string message = "Kamu tidak punya akses ke data ini.") =>
        StatusCode(StatusCodes.Status403Forbidden, new ApiError("forbidden", message));

    protected ObjectResult NotFoundError(string code = "not_found", string message = "Data tidak ditemukan.") =>
        NotFound(new ApiError(code, message));

    protected ObjectResult ConflictError(string code, string message, object? detail = null) =>
        Conflict(new ApiError(code, message, detail));

    protected ObjectResult BadRequestError(string code, string message, object? detail = null) =>
        BadRequest(new ApiError(code, message, detail));

    /// <summary>Clamps paging input and writes <c>X-Total-Count</c> (exposed via CORS).</summary>
    protected (int Limit, int Offset) Page(int? limit, int? offset, int maxLimit = MaxPageSize)
    {
        var l = Math.Clamp(limit ?? DefaultPageSize, 1, maxLimit);
        var o = Math.Max(offset ?? 0, 0);
        return (l, o);
    }

    protected void SetTotalCount(int total) => Response.Headers["X-Total-Count"] = total.ToString();
}
