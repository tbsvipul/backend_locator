using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;
using NaviDeals.AdminAPI.DTOs.Admin;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/admin/reviews")]
[Authorize]
public class AdminReviewsController : ControllerBase
{
    private readonly IAdminReviewService _reviewService;
    public AdminReviewsController(IAdminReviewService reviewService) => _reviewService = reviewService;

    [HttpGet]
    [RequirePermission(Permissions.ModerationView)]
    public async Task<IActionResult> GetAllReviews([FromQuery] AdminReviewListQueryDto query)
    {
        var result = await _reviewService.GetReviewsAsync(query);
        return Ok(ApiResponse<PagedResponse<AdminReviewSummaryDto>>.Ok(result));
    }

    [HttpPut("{reviewId:guid}/status")]
    [RequirePermission(Permissions.ModerationEdit)]
    public async Task<IActionResult> UpdateStatus(Guid reviewId, [FromBody] UpdateReviewStatusDto dto)
    {
        await _reviewService.UpdateStatusAsync(reviewId, dto);
        return NoContent();
    }
}
