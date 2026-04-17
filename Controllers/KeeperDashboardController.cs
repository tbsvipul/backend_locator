using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Keepers;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Helpers;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/keeper")]
[Authorize]
public class KeeperDashboardController : ControllerBase
{
    private readonly IKeeperDashboardService _dashboardService;
    private readonly IAnalyticsService _analyticsService;

    public KeeperDashboardController(IKeeperDashboardService dashboardService, IAnalyticsService analyticsService)
    {
        _dashboardService = dashboardService;
        _analyticsService = analyticsService;
    }

    /// <summary>GET /api/v1/keeper/dashboard — Keeper home dashboard (traffic overview).</summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        var keeperId = User.GetUserId();
        var result = await _dashboardService.GetDashboardAsync(keeperId);
        return Ok(ApiResponse<KeeperDashboardDto>.Ok(result));
    }

    /// <summary>GET /api/v1/keeper/traffic — Live & predicted traffic near shop.</summary>
    [HttpGet("traffic")]
    public async Task<IActionResult> GetTraffic([FromQuery] Guid? shopId)
    {
        if (shopId == null || shopId == Guid.Empty)
            return BadRequest(ApiResponse<object>.Fail("VALIDATION_ERROR", "shopId is required."));
        var result = await _dashboardService.GetTrafficAnalyticsAsync(shopId.Value);
        return Ok(ApiResponse<KeeperTrafficDto>.Ok(result));
    }

    /// <summary>GET /api/v1/keeper/analytics — Redemption analytics & reports.</summary>
    [HttpGet("analytics")]
    public async Task<IActionResult> GetAnalytics()
    {
        var keeperId = User.GetUserId();
        // Reuse the general analytics service for keeper-scoped data
        var result = await _analyticsService.GetRealTimeMetricsAsync();
        return Ok(ApiResponse<object>.Ok(result));
    }
}
