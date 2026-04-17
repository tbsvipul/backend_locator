using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;
using NaviDeals.AdminAPI.Data;
using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Models.Enums;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/admin/reviews")]
[Authorize]
public class AdminReviewsController : ControllerBase
{
    private readonly AppDbContext _db;
    public AdminReviewsController(AppDbContext db) => _db = db;

    [HttpGet]
    [RequirePermission(Permissions.ModerationView)]
    public async Task<IActionResult> GetAllReviews([FromQuery] Guid? shopId, [FromQuery] string? status)
    {
        var q = _db.Reviews.Include(r => r.User).Include(r => r.Shop).AsQueryable();
        
        if (shopId.HasValue)
            q = q.Where(r => r.ShopId == shopId.Value);

        if (!string.IsNullOrEmpty(status) && Enum.TryParse<ReviewStatus>(status, true, out var s))
            q = q.Where(r => r.Status == s);

        var reviews = await q.OrderByDescending(r => r.CreatedAt).ToListAsync();
        return Ok(ApiResponse<object>.Ok(reviews.Select(r => new {
            r.ReviewId,
            userName = r.User != null ? $"{r.User.FirstName} {r.User.LastName}" : "Anonymous",
            shopName = r.Shop?.Name ?? "Unknown",
            r.Rating,
            r.Comment,
            status = r.Status.ToString(),
            r.CreatedAt,
            r.Reply,
            r.RepliedAt
        })));
    }

    [HttpPut("{reviewId:guid}/status")]
    [RequirePermission(Permissions.ModerationEdit)]
    public async Task<IActionResult> UpdateStatus(Guid reviewId, [FromBody] UpdateReviewStatusDto dto)
    {
        var review = await _db.Reviews.FindAsync(reviewId);
        if (review == null) return NotFound();

        if (Enum.TryParse<ReviewStatus>(dto.Status, true, out var s))
        {
            review.Status = s;
            await _db.SaveChangesAsync();
            return NoContent();
        }
        return BadRequest("Invalid status");
    }
}

public class UpdateReviewStatusDto
{
    public string Status { get; set; } = string.Empty;
}
