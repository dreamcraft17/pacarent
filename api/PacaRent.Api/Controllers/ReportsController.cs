using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PacaRent.Api.Extensions;
using PacaRent.Api.Models;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Controllers;

[Route("api/v1/reports")]
[Authorize]
public class ReportsController(PacaRentDbContext db, INotificationService notify, IAuditService audit) : ApiControllerBase
{
    [HttpGet("categories")]
    [AllowAnonymous]
    public IActionResult Categories() => Ok(ReportCategories.All);

    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Create([FromBody] CreateReportRequest req, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        if (!Enum.TryParse<ReportTargetType>(req.TargetType, true, out var targetType) || !Enum.IsDefined(targetType))
        {
            return BadRequestError("invalid_target_type", "Jenis laporan tidak valid.");
        }

        if (req.TargetId == userId)
        {
            return BadRequestError("invalid_target", "Tidak bisa melaporkan diri sendiri.");
        }

        if (string.IsNullOrWhiteSpace(req.Reason))
        {
            return BadRequestError("reason_required", "Alasan laporan wajib diisi.");
        }

        var category = string.IsNullOrWhiteSpace(req.Category) ? "other" : req.Category.Trim().ToLowerInvariant();
        if (!ReportCategories.IsValid(category))
        {
            return BadRequestError("invalid_category", "Kategori laporan tidak valid.");
        }

        var report = new Report
        {
            Category = category,
            Id = Guid.NewGuid(),
            ReporterId = userId.Value,
            TargetType = targetType,
            TargetId = req.TargetId,
            Reason = req.Reason.Trim(),
            Description = (req.Description ?? "").Trim(),
            Status = ReportStatus.New
        };
        db.Reports.Add(report);
        await db.SaveChangesAsync(ct);

        await db.NotifyAdminsAsync(notify, NotificationType.Report, "Laporan baru", report.Reason, ct);
        await audit.LogAsync(userId, "create_report", "report", report.Id.ToString(), null, ct);
        return Created($"{ApiVersioning.Prefix}/reports/{report.Id}", new { report.Id, report.Status });
    }
}
