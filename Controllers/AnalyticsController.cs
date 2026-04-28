using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;
using NaviDeals.AdminAPI.DTOs.Analytics;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/admin/analytics")]
[Authorize]
public class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analyticsService;
    public AnalyticsController(IAnalyticsService analyticsService) => _analyticsService = analyticsService;

    [HttpGet("dashboard")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetDashboard([FromQuery] string? range)
        => Ok(ApiResponse<object>.Ok(await _analyticsService.GetFullDashboardAsync()));

    [HttpGet("users")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetUsers([FromQuery] string? range)
        => Ok(ApiResponse<object>.Ok(await _analyticsService.GetUserAnalyticsAsync(range)));

    [HttpGet("journeys")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetJourneys([FromQuery] string? range)
        => Ok(ApiResponse<object>.Ok(await _analyticsService.GetJourneyAnalyticsAsync(range)));

    [HttpGet("revenue")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetRevenue([FromQuery] string? range)
        => Ok(ApiResponse<object>.Ok(await _analyticsService.GetRevenueAnalyticsAsync(range)));

    [HttpGet("realtime")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetRealtime()
        => Ok(ApiResponse<object>.Ok(await _analyticsService.GetRealTimeMetricsAsync()));

    [HttpGet("reports/{reportType}")]
    [RequirePermission(Permissions.ReportsGenerate)]
    public async Task<IActionResult> GetReport(string reportType, [FromQuery] string? range, [FromQuery] string format = "json")
    {
        var result = await _analyticsService.GetPrebuiltReportAsync(reportType, range, format);
        if (format == "csv") return File((byte[])result, "text/csv", $"{reportType}.csv");
        return Ok(ApiResponse<object>.Ok(result));
    }

    [HttpPost("reports/custom")]
    [RequirePermission(Permissions.ReportsGenerate)]
    public async Task<IActionResult> CustomReport([FromBody] GenerateCustomReportDto dto)
        => Ok(ApiResponse<object>.Ok(await _analyticsService.GenerateCustomReportAsync(dto)));
}
