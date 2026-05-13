using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;
using System.Security.Claims;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/admin/notifications")]
[Authorize]
public class AdminNotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public AdminNotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    [RequirePermission(Permissions.NotificationsView)]
    public async Task<IActionResult> GetNotifications([FromQuery] PaginationParams paging, [FromQuery] string? status)
    {
        var result = await _notificationService.GetNotificationsAsync(paging, status);
        return Ok(ApiResponse<PagedResponse<NotificationSummaryDto>>.Ok(result));
    }

    [HttpGet("stats")]
    [RequirePermission(Permissions.NotificationsView)]
    public async Task<IActionResult> GetStats()
    {
        var result = await _notificationService.GetNotificationStatsAsync();
        return Ok(ApiResponse<NotificationStatsDto>.Ok(result));
    }

    [HttpGet("{id}")]
    [RequirePermission(Permissions.NotificationsView)]
    public async Task<IActionResult> GetNotification(Guid id)
    {
        var result = await _notificationService.GetNotificationByIdAsync(id);
        return Ok(ApiResponse<NotificationDetailDto>.Ok(result));
    }

    [HttpPost]
    [RequirePermission(Permissions.NotificationsSend)]
    public async Task<IActionResult> CreateNotification([FromBody] CreateNotificationDto dto)
    {
        var adminId = Guid.Parse(User.FindFirstValue("uid") ?? Guid.Empty.ToString());
        var result = await _notificationService.CreateNotificationAsync(dto, adminId);
        return Ok(ApiResponse<NotificationDetailDto>.Ok(result, "Notification created successfully"));
    }

    [HttpPut("{id}")]
    [RequirePermission(Permissions.NotificationsSend)]
    public async Task<IActionResult> UpdateNotification(Guid id, [FromBody] UpdateNotificationDto dto)
    {
        await _notificationService.UpdateNotificationAsync(id, dto);
        return Ok(ApiResponse<object?>.Ok(null, "Notification updated successfully"));
    }

    [HttpDelete("{id}")]
    [RequirePermission(Permissions.NotificationsSend)]
    public async Task<IActionResult> DeleteNotification(Guid id)
    {
        await _notificationService.DeleteNotificationAsync(id);
        return Ok(ApiResponse<object?>.Ok(null, "Notification deleted successfully"));
    }

    [HttpPost("{id}/send")]
    [RequirePermission(Permissions.NotificationsSend)]
    public async Task<IActionResult> SendNotification(Guid id)
    {
        await _notificationService.SendNotificationAsync(id);
        return Ok(ApiResponse<object?>.Ok(null, "Notification triggered for sending"));
    }
}

