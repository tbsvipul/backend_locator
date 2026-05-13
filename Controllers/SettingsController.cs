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
        Ok(ApiResponse<object>.Ok(await _settingsService.GetSettingsAsync(HttpContext.RequestAborted)));

    [HttpPut("settings")]
    [RequirePermission(Permissions.SettingsEdit)]
    public async Task<IActionResult> UpdateSettings([FromBody] UpdateSettingsDto dto)
    {
        await _settingsService.UpdateSettingsAsync(dto, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpGet("settings/security")]
    [RequirePermission(Permissions.SystemView)]
    public async Task<IActionResult> GetSecurity() =>
        Ok(ApiResponse<object>.Ok(await _settingsService.GetSecuritySettingsAsync(HttpContext.RequestAborted)));

    [HttpPut("settings/security")]
    [RequirePermission(Permissions.SettingsEdit)]
    public async Task<IActionResult> UpdateSecurity([FromBody] UpdateSecurityDto dto)
    {
        await _settingsService.UpdateSecuritySettingsAsync(dto, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpGet("admins")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> GetAdmins([FromQuery] AdminListQueryDto query) =>
        Ok(ApiResponse<PagedResponse<AdminListItemDto>>.Ok(await _settingsService.GetAdminsAsync(query, HttpContext.RequestAborted)));

    [HttpPost("admins")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> CreateAdmin([FromBody] CreateAdminRequestDto dto) =>
        Created("", ApiResponse<AdminDetailDto>.Ok(await _settingsService.CreateAdminAsync(dto, HttpContext.RequestAborted)));

    [HttpGet("admins/{adminId:guid}")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> GetAdmin(Guid adminId) =>
        Ok(ApiResponse<AdminDetailDto>.Ok(await _settingsService.GetAdminAsync(adminId, HttpContext.RequestAborted)));

    [HttpPut("admins/{adminId:guid}")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> UpdateAdmin(Guid adminId, [FromBody] UpdateAdminRequestDto dto)
    {
        await _settingsService.UpdateAdminAsync(adminId, dto, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpDelete("admins/{adminId:guid}")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> DeleteAdmin(Guid adminId)
    {
        await _settingsService.DeleteAdminAsync(adminId, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost("admins/{adminId:guid}/reset-password")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> ResetAdminPassword(Guid adminId)
    {
        await _settingsService.ResetAdminPasswordAsync(adminId, HttpContext.RequestAborted);
        return Ok(ApiResponse<object?>.Ok(null, "Password reset email sent"));
    }

    [HttpPost("admins/{adminId:guid}/sessions/terminate")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> TerminateAdminSessions(Guid adminId)
    {
        await _settingsService.TerminateAdminSessionsAsync(adminId, HttpContext.RequestAborted);
        return NoContent();
    }
}
