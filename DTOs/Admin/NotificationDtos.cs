using System.ComponentModel.DataAnnotations;
using NaviDeals.AdminAPI.Models.Enums;
using NaviDeals.AdminAPI.DTOs.Common;

namespace NaviDeals.AdminAPI.DTOs.Admin;

public class NotificationSummaryDto
{
    public Guid NotificationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string TargetAudience { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? ScheduledAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public int RecipientCount { get; set; }
}

public class NotificationDetailDto : NotificationSummaryDto
{
    public DateTime? ExpiresAt { get; set; }
    public Guid? SentById { get; set; }
    public string? SentByName { get; set; }
    public string? MetadataJson { get; set; }
}

public class CreateNotificationDto
{
    [Required]
    public string Title { get; set; } = string.Empty;
    [Required]
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "SystemMessage";
    public string Priority { get; set; } = "Normal";
    public string TargetAudience { get; set; } = "all";
    public DateTime? ScheduledAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? MetadataJson { get; set; }
    public bool SendImmediately { get; set; } = false;
}

public class UpdateNotificationDto
{
    [Required]
    public string Title { get; set; } = string.Empty;
    [Required]
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "SystemMessage";
    public string Priority { get; set; } = "Normal";
    public string TargetAudience { get; set; } = "all";
    public DateTime? ScheduledAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? MetadataJson { get; set; }
}

public class NotificationStatsDto
{
    public int TotalNotifications { get; set; }
    public int SentNotifications { get; set; }
    public int ScheduledNotifications { get; set; }
    public int DraftNotifications { get; set; }
}
