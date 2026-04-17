using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;
using NaviDeals.AdminAPI.Data;
using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Models.Enums;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/admin/notifications")]
[Authorize]
public class AdminNotificationsController : ControllerBase
{
    private readonly AppDbContext _db;
    public AdminNotificationsController(AppDbContext db) => _db = db;

    [HttpGet("history")]
    [RequirePermission(Permissions.NotificationsView)]
    public async Task<IActionResult> GetHistory()
    {
        var notifications = await _db.Notifications.OrderByDescending(n => n.CreatedAt).Take(50).ToListAsync();
        return Ok(ApiResponse<object>.Ok(notifications));
    }

    [HttpPost("send")]
    [RequirePermission(Permissions.NotificationsSend)]
    public async Task<IActionResult> SendBulkNotification([FromBody] BulkNotificationRequestDto dto)
    {
        // In a real app, this would use FCM or a background job.
        // For the stub, we record it in the DB.
        
        var notification = new Notification {
            Title = dto.Title,
            Message = dto.Message,
            Type = NotificationType.SystemMessage,
            TargetRole = dto.TargetRole // New field to be added to entity if needed, or just message field
        };

        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { notificationId = notification.NotificationId }, "Notification sent to target audience"));
    }
}

public class BulkNotificationRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string TargetRole { get; set; } = "all"; // all | keeper | customer
}
