using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;
using NaviDeals.AdminAPI.DTOs.Settings;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _settingsService;
    public SettingsController(ISettingsService settingsService) => _settingsService = settingsService;

    [HttpGet("settings")]
    [RequirePermission(Permissions.SystemView)]
    public async Task<IActionResult> GetSettings() =>
        Ok(ApiResponse<object>.Ok(await _settingsService.GetSettingsAsync()));

    [HttpPut("settings")]
    [RequirePermission(Permissions.SettingsEdit)]
    public async Task<IActionResult> UpdateSettings([FromBody] UpdateSettingsDto dto)
    {
        await _settingsService.UpdateSettingsAsync(dto);
        return NoContent();
    }

    [HttpGet("settings/security")]
    [RequirePermission(Permissions.SystemView)]
    public async Task<IActionResult> GetSecurity() =>
        Ok(ApiResponse<object>.Ok(await _settingsService.GetSecuritySettingsAsync()));

    [HttpPut("settings/security")]
    [RequirePermission(Permissions.SettingsEdit)]
    public async Task<IActionResult> UpdateSecurity([FromBody] UpdateSecurityDto dto)
    {
        await _settingsService.UpdateSecuritySettingsAsync(dto);
        return NoContent();
    }

    [HttpGet("admins")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> GetAdmins([FromQuery] object query) =>
        Ok(await _settingsService.GetAdminsAsync(query));

    [HttpPost("admins")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> CreateAdmin([FromBody] CreateAdminRequestDto dto) =>
        Created("", ApiResponse<object>.Ok(await _settingsService.CreateAdminAsync(dto)));

    [HttpGet("admins/{adminId:guid}")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> GetAdmin(Guid adminId) =>
        Ok(ApiResponse<object>.Ok(await _settingsService.GetAdminAsync(adminId)));

    [HttpPut("admins/{adminId:guid}")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> UpdateAdmin(Guid adminId, [FromBody] UpdateAdminRequestDto dto)
    {
        await _settingsService.UpdateAdminAsync(adminId, dto);
        return NoContent();
    }

    [HttpDelete("admins/{adminId:guid}")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> DeleteAdmin(Guid adminId)
    {
        await _settingsService.DeleteAdminAsync(adminId);
        return NoContent();
    }

    [HttpPost("admins/{adminId:guid}/reset-password")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> ResetAdminPassword(Guid adminId)
    {
        await _settingsService.ResetAdminPasswordAsync(adminId);
        return Ok(ApiResponse<object?>.Ok(null, "Password reset email sent"));
    }

    [HttpPost("admins/{adminId:guid}/sessions/terminate")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> TerminateAdminSessions(Guid adminId)
    {
        await _settingsService.TerminateAdminSessionsAsync(adminId);
        return NoContent();
    }
}
