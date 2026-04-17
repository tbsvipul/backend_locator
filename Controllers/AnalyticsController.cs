using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/analytics")]
[Authorize]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analyticsService;
    public AnalyticsController(IAnalyticsService analyticsService) => _analyticsService = analyticsService;

    [HttpGet("dashboard")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetDashboard([FromQuery] object query)
        => Ok(ApiResponse<object>.Ok(await _analyticsService.GetFullDashboardAsync()));

    [HttpGet("users")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetUsers([FromQuery] object query)
        => Ok(ApiResponse<object>.Ok(await _analyticsService.GetUserAnalyticsAsync(query)));

    [HttpGet("journeys")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetJourneys([FromQuery] object query)
        => Ok(ApiResponse<object>.Ok(await _analyticsService.GetJourneyAnalyticsAsync(query)));

    [HttpGet("revenue")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetRevenue([FromQuery] object query)
        => Ok(ApiResponse<object>.Ok(await _analyticsService.GetRevenueAnalyticsAsync(query)));

    [HttpGet("realtime")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetRealtime()
        => Ok(ApiResponse<object>.Ok(await _analyticsService.GetRealTimeMetricsAsync()));

    [HttpGet("reports/{reportType}")]
    [RequirePermission(Permissions.ReportsGenerate)]
    public async Task<IActionResult> GetReport(string reportType, [FromQuery] object query, [FromQuery] string format = "json")
    {
        var result = await _analyticsService.GetPrebuiltReportAsync(reportType, query, format);
        if (format == "csv") return File((byte[])result, "text/csv", $"{reportType}.csv");
        return Ok(ApiResponse<object>.Ok(result));
    }

    [HttpPost("reports/custom")]
    [RequirePermission(Permissions.ReportsGenerate)]
    public async Task<IActionResult> CustomReport([FromBody] object dto)
        => Ok(ApiResponse<object>.Ok(await _analyticsService.GenerateCustomReportAsync(dto)));
}
