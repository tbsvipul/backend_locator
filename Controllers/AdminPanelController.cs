using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Constants;
using NaviDeals.AdminAPI.DTOs.Users;
using NaviDeals.AdminAPI.Filters;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize]
public class AdminPanelController : ControllerBase
{
    private readonly IAdminPanelService _adminService;
    private readonly IRuleService _ruleService;

    public AdminPanelController(IAdminPanelService adminService, IRuleService ruleService)
    {
        _adminService = adminService;
        _ruleService = ruleService;
    }

    [HttpGet("dashboard")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetDashboard()
        => Ok(ApiResponse<AdminDashboardSummaryDto>.Ok(await _adminService.GetDashboardSummaryAsync()));

    [HttpGet("journeys")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetJourneys([FromQuery] PaginationParams paging)
        => Ok(ApiResponse<PagedResponse<JourneyHistoryDto>>.Ok(await _adminService.GetJourneysAsync(paging)));

    [HttpPost("push")]
    [RequirePermission(Permissions.AdminsManage)] // Or a new permission for Push
    public async Task<IActionResult> SendPush([FromBody] PushNotificationRequestDto dto)
    {
        await _adminService.SendPushNotificationAsync(dto);
        return Ok(ApiResponse<object?>.Ok(null, "Push notification sent"));
    }

    [HttpGet("rules")]
    [RequirePermission(Permissions.SystemView)]
    public async Task<IActionResult> GetRules()
        => Ok(ApiResponse<List<object>>.Ok(await _ruleService.GetRulesAsync()));

    [HttpPost("rule")]
    [RequirePermission(Permissions.SettingsEdit)]
    public async Task<IActionResult> AddRule([FromBody] CreateRuleDto dto)
    {
        await _ruleService.AddRuleAsync(dto);
        return Created("", ApiResponse<object?>.Ok(null, "Rule added"));
    }
}
