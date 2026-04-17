using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    public NotificationsController(INotificationService notificationService) => _notificationService = notificationService;

    /// POST /api/v1/notifications/send
    [HttpPost("send")]
    [RequirePermission(Permissions.NotificationsSend)]
    public async Task<IActionResult> SendNotification([FromBody] object dto)
    {
        var result = await _notificationService.SendNotificationAsync(dto);
        return Ok(ApiResponse<object>.Ok(result, "Notification sent successfully"));
    }

    /// GET /api/v1/notifications/history
    [HttpGet("history")]
    [RequirePermission(Permissions.NotificationsView)]
    public async Task<IActionResult> GetHistory([FromQuery] object query)
        => Ok(await _notificationService.GetNotificationHistoryAsync(query));
}
