using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PacaRent.Api.Extensions;
using PacaRent.Api.Models;
using PacaRent.Core.Entities;
using PacaRent.Core.Enums;
using PacaRent.Core.Rules;
using PacaRent.Infra.Data;
using PacaRent.Infra.Services;

namespace PacaRent.Api.Controllers;

[Route("api/v1/reviews")]
[Authorize]
public class ReviewsController(PacaRentDbContext db, IAuditService audit) : ApiControllerBase
{
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Write)]
    public async Task<IActionResult> Create([FromBody] CreateReviewRequest req, CancellationToken ct)
    {
        var userId = CurrentUserId;
        if (userId is null) return UnauthorizedError();
        if (req.Rating is < 1 or > 5)
        {
            return BadRequestError("rating_invalid", "Rating 1-5.");
        }

        var booking = await db.Bookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == req.BookingId, ct);
        if (booking is null) return NotFoundError("booking_not_found", "Booking tidak ditemukan.");
        if (booking.UserId != userId && booking.PartnerId != userId)
        {
            return ForbiddenError();
        }

        if (booking.Status != BookingStatus.Completed)
        {
            return ConflictError("not_completed", "Ulasan hanya setelah layanan selesai.");
        }

        // Hanya customer yang boleh mengulas talent, dan hanya dari janji temu yang selesai (AppointmentLifecycle.CanReview).
        if (!AppointmentLifecycle.CanReview(booking, userId.Value))
        {
            return ForbiddenError("Ulasan hanya dari customer untuk janji temu yang sudah selesai.");
        }

        var expectedTarget = booking.PartnerId;
        if (req.TargetId != expectedTarget)
        {
            return BadRequestError("invalid_target", "Target ulasan tidak valid.");
        }

        var exists = await db.Reviews.AnyAsync(r => r.BookingId == req.BookingId && r.ReviewerId == userId, ct);
        if (exists)
        {
            return ConflictError("already_reviewed", "Anda sudah memberi ulasan.");
        }

        var review = new Review
        {
            Id = Guid.NewGuid(),
            BookingId = req.BookingId,
            ReviewerId = userId.Value,
            TargetId = req.TargetId,
            Rating = req.Rating,
            Comment = string.IsNullOrWhiteSpace(req.Comment) ? null : req.Comment.Trim()
        };
        db.Reviews.Add(review);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Unique (BookingId, ReviewerId) — a concurrent duplicate submit.
            return ConflictError("already_reviewed", "Anda sudah memberi ulasan.");
        }

        await audit.LogAsync(userId, "create_review", "review", review.Id.ToString(), null, ct);
        return Created($"{ApiVersioning.Prefix}/reviews/{review.Id}", review.ToDto());
    }
}
