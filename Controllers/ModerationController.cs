using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;
using NaviDeals.AdminAPI.DTOs.Moderation;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/moderation")]
[Authorize]
public class ModerationController : ControllerBase
{
    private readonly IModerationService _moderationService;
    public ModerationController(IModerationService moderationService) => _moderationService = moderationService;

    [HttpGet("queue")]
    [RequirePermission(Permissions.ModerationView)]
    public async Task<IActionResult> GetQueue([FromQuery] ModerationQueueQueryDto query)
        => Ok(ApiResponse<PagedResponse<ModerationQueueItemDto>>.Ok(await _moderationService.GetQueueAsync(query, HttpContext.RequestAborted)));

    [HttpGet("{itemId:guid}")]
    [RequirePermission(Permissions.ModerationView)]
    public async Task<IActionResult> GetDetail(Guid itemId)
        => Ok(ApiResponse<ModerationQueueItemDto>.Ok(await _moderationService.GetItemDetailAsync(itemId, HttpContext.RequestAborted)));

    [HttpPost("{itemId:guid}/approve")]
    [RequirePermission(Permissions.ModerationApprove)]
    public async Task<IActionResult> Approve(Guid itemId, [FromBody] ApproveDto dto)
    {
        await _moderationService.ApproveAsync(itemId, dto, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost("{itemId:guid}/reject")]
    [RequirePermission(Permissions.ModerationReject)]
    public async Task<IActionResult> Reject(Guid itemId, [FromBody] RejectDto dto)
    {
        await _moderationService.RejectAsync(itemId, dto, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPut("{itemId:guid}/edit")]
    [RequirePermission(Permissions.ModerationEdit)]
    public async Task<IActionResult> Edit(Guid itemId, [FromBody] EditDto dto)
    {
        await _moderationService.EditContentAsync(itemId, dto, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost("{itemId:guid}/escalate")]
    [RequirePermission(Permissions.ModerationApprove)]
    public async Task<IActionResult> Escalate(Guid itemId, [FromBody] EscalateDto dto)
    {
        await _moderationService.EscalateAsync(itemId, dto, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost("{itemId:guid}/hide")]
    [RequirePermission(Permissions.ModerationEdit)]
    public async Task<IActionResult> Hide(Guid itemId)
    {
        await _moderationService.HideAsync(itemId, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpGet("reports")]
    [RequirePermission(Permissions.ModerationView)]
    public async Task<IActionResult> GetReports([FromQuery] object query)
        => Ok(ApiResponse<object>.Ok(await _moderationService.GetReportsAsync(query, HttpContext.RequestAborted)));

    [HttpPost("reports/{reportId:guid}/dismiss")]
    [RequirePermission(Permissions.ModerationApprove)]
    public async Task<IActionResult> DismissReport(Guid reportId, [FromBody] DismissReportDto dto)
    {
        await _moderationService.DismissReportAsync(reportId, dto, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost("reports/{reportId:guid}/action")]
    [RequirePermission(Permissions.ModerationApprove)]
    public async Task<IActionResult> ActionOnReport(Guid reportId, [FromBody] ActionOnReportDto dto)
    {
        await _moderationService.TakeActionOnReportAsync(reportId, dto, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpGet("stats")]
    [RequirePermission(Permissions.ModerationView)]
    public async Task<IActionResult> GetStats()
        => Ok(ApiResponse<object>.Ok(await _moderationService.GetStatsAsync(HttpContext.RequestAborted)));
}
