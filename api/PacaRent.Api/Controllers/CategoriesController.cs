using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PacaRent.Api.Models;
using PacaRent.Infra.Data;

namespace PacaRent.Api.Controllers;

[Route("api/v1/categories")]
[AllowAnonymous]
public class CategoriesController(PacaRentDbContext db) : ApiControllerBase
{
    /// <summary>Active categories, "Sewa pacar" first. Seeding happens at startup, not here —
    /// a GET must not write.</summary>
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var items = await db.Categories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
        var ordered = items
            .OrderBy(c => c.Name.Equals("Sewa pacar", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .Select(c => new { c.Id, c.Name, c.IsActive })
            .ToList();
        Response.Headers.CacheControl = "public, max-age=300";
        return Ok(ordered);
    }
}
