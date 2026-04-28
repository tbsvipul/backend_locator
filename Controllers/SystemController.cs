using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;
using NaviDeals.AdminAPI.DTOs.System;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public class SystemController : ControllerBase
{
    private readonly ISystemService _systemService;
    public SystemController(ISystemService systemService) => _systemService = systemService;

    [HttpGet("config")]
    [AllowAnonymous]
    public async Task<IActionResult> GetConfig()
        => Ok(ApiResponse<NaviDeals.AdminAPI.DTOs.System.SystemConfigDto>.Ok(await _systemService.GetConfigAsync()));

    [HttpGet("system/health")]
    [RequirePermission(Permissions.SystemView)]
    public async Task<IActionResult> GetHealth()
        => Ok(ApiResponse<object>.Ok(await _systemService.GetHealthAsync()));

    [HttpGet("system/errors")]
    [RequirePermission(Permissions.SystemView)]
    public async Task<IActionResult> GetErrors([FromQuery] PaginationParams paging)
        => Ok(await _systemService.GetErrorLogsAsync(paging));

    [HttpPut("system/errors/{logId:guid}/resolve")]
    [RequirePermission(Permissions.SettingsEdit)]
    public async Task<IActionResult> ResolveError(Guid logId, [FromBody] ResolveErrorDto dto)
    {
        await _systemService.ResolveErrorAsync(logId, dto);
        return NoContent();
    }

    [HttpGet("system/api-performance")]
    [RequirePermission(Permissions.SystemView)]
    public async Task<IActionResult> GetApiPerformance([FromQuery] object query)
        => Ok(ApiResponse<object>.Ok(await _systemService.GetApiPerformanceAsync(query)));

    [HttpGet("system/alerts")]
    [RequirePermission(Permissions.SystemView)]
    public async Task<IActionResult> GetAlerts()
        => Ok(ApiResponse<object>.Ok(await _systemService.GetAlertsAsync()));

    [HttpPost("system/maintenance-mode")]
    [RequirePermission(Permissions.SettingsEdit)]
    public async Task<IActionResult> ToggleMaintenanceMode([FromBody] ToggleMaintenanceModeDto dto)
    {
        await _systemService.ToggleMaintenanceModeAsync(dto);
        return Ok(ApiResponse<object?>.Ok(null, "Maintenance mode updated"));
    }

    [HttpGet("audit-logs")]
    [RequirePermission(Permissions.SystemView)]
    public async Task<IActionResult> GetAuditLogs([FromQuery] PaginationParams paging)
        => Ok(await _systemService.GetAuditLogsAsync(paging));
}
