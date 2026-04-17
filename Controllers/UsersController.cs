using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Users;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService) => _userService = userService;

    /// GET /api/v1/users
    [HttpGet]
    [RequirePermission(Permissions.UsersView)]
    public async Task<IActionResult> GetUsers([FromQuery] UserListQueryDto query)
    {
        var result = await _userService.GetUsersAsync(query);
        return Ok(result);
    }

    /// GET /api/v1/users/{userId}
    [HttpGet("{userId:guid}")]
    [RequirePermission(Permissions.UsersView)]
    public async Task<IActionResult> GetUser(Guid userId)
    {
        var result = await _userService.GetUserDetailAsync(userId);
        return Ok(ApiResponse<UserDetailDto>.Ok(result));
    }

    /// GET /api/v1/users/{userId}/activity
    [HttpGet("{userId:guid}/activity")]
    [RequirePermission(Permissions.UsersView)]
    public async Task<IActionResult> GetUserActivity(Guid userId)
    {
        var result = await _userService.GetUserActivityAsync(userId);
        return Ok(ApiResponse<UserActivityDto>.Ok(result));
    }

    /// GET /api/v1/users/{userId}/login-history
    [HttpGet("{userId:guid}/login-history")]
    [RequirePermission(Permissions.UsersView)]
    public async Task<IActionResult> GetLoginHistory(Guid userId, [FromQuery] PaginationParams paging)
    {
        var result = await _userService.GetLoginHistoryAsync(userId, paging);
        return Ok(result);
    }

    /// PUT /api/v1/users/{userId}/status
    [HttpPut("{userId:guid}/status")]
    [RequirePermission(Permissions.UsersEdit)]
    public async Task<IActionResult> UpdateStatus(Guid userId, [FromBody] UpdateStatusRequestDto dto)
    {
        await _userService.UpdateStatusAsync(userId, dto);
        return NoContent();
    }

    /// POST /api/v1/users/{userId}/force-password-reset
    [HttpPost("{userId:guid}/force-password-reset")]
    [RequirePermission(Permissions.UsersEdit)]
    public async Task<IActionResult> ForcePasswordReset(Guid userId)
    {
        await _userService.ForcePasswordResetAsync(userId);
        return Ok(ApiResponse<object?>.Ok(null, "Password reset email sent"));
    }

    /// POST /api/v1/users/{userId}/reset-2fa
    [HttpPost("{userId:guid}/reset-2fa")]
    [RequirePermission(Permissions.UsersEdit)]
    public async Task<IActionResult> Reset2FA(Guid userId)
    {
        await _userService.Reset2FAAsync(userId);
        return NoContent();
    }

    /// DELETE /api/v1/users/{userId}/sessions
    [HttpDelete("{userId:guid}/sessions")]
    [RequirePermission(Permissions.UsersEdit)]
    public async Task<IActionResult> TerminateSessions(Guid userId)
    {
        await _userService.TerminateSessionsAsync(userId);
        return NoContent();
    }

    /// POST /api/v1/users/{userId}/suspend
    [HttpPost("{userId:guid}/suspend")]
    [RequirePermission(Permissions.UsersSuspend)]
    public async Task<IActionResult> Suspend(Guid userId, [FromBody] SuspendUserRequestDto dto)
    {
        await _userService.SuspendUserAsync(userId, dto);
        return NoContent();
    }

    /// POST /api/v1/users/{userId}/ban
    [HttpPost("{userId:guid}/ban")]
    [RequirePermission(Permissions.UsersBan)]
    public async Task<IActionResult> Ban(Guid userId, [FromBody] BanUserRequestDto dto)
    {
        await _userService.BanUserAsync(userId, dto);
        return NoContent();
    }

    /// POST /api/v1/users/{userId}/warn
    [HttpPost("{userId:guid}/warn")]
    [RequirePermission(Permissions.UsersEdit)]
    public async Task<IActionResult> Warn(Guid userId, [FromBody] WarnUserRequestDto dto)
    {
        await _userService.SendWarningAsync(userId, dto);
        return NoContent();
    }

    /// POST /api/v1/users/bulk-action
    [HttpPost("bulk-action")]
    [RequirePermission(Permissions.UsersEdit)]
    public async Task<IActionResult> BulkAction([FromBody] BulkActionRequestDto dto)
    {
        await _userService.BulkActionAsync(dto);
        return NoContent();
    }

    /// GET /api/v1/users/export
    [HttpGet("export")]
    [RequirePermission(Permissions.UsersExport)]
    public async Task Export([FromQuery] UserListQueryDto query)
    {
        var filename = $"users-export-{DateTime.UtcNow:yyyyMMddHHmm}.csv";
        Response.ContentType = "text/csv";
        Response.Headers.Append("Content-Disposition", $"attachment; filename={filename}");

        await _userService.ExportToCsvToStreamAsync(Response.Body, query);
        await Response.Body.FlushAsync();
    }

    /// PUT /api/v1/users/{userId}/convert-role
    [HttpPut("{userId:guid}/convert-role")]
    [RequirePermission(Permissions.AdminsManage)]
    public async Task<IActionResult> ConvertRole(Guid userId, [FromBody] ConvertRoleRequestDto dto)
    {
        await _userService.ConvertRoleAsync(userId, dto);
        return NoContent();
    }

    /// POST /api/v1/users/{userId}/unban
    [HttpPost("{userId:guid}/unban")]
    [RequirePermission(Permissions.UsersBan)]
    public async Task<IActionResult> Unban(Guid userId)
    {
        await _userService.UnbanUserAsync(userId);
        return Ok(ApiResponse<object?>.Ok(null, "User unbanned successfully"));
    }

    /// POST /api/v1/users/{userId}/unsuspend
    [HttpPost("{userId:guid}/unsuspend")]
    [RequirePermission(Permissions.UsersSuspend)]
    public async Task<IActionResult> Unsuspend(Guid userId)
    {
        await _userService.UnsuspendUserAsync(userId);
        return Ok(ApiResponse<object?>.Ok(null, "User unsuspended successfully"));
    }
}
