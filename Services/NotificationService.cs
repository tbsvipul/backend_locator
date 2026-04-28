using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Models.Enums;
using NaviDeals.AdminAPI.Services.Interfaces;

namespace NaviDeals.AdminAPI.Services;

public class NotificationService : INotificationService
{
    private readonly AppDbContext _db;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(AppDbContext db, ILogger<NotificationService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResponse<NotificationSummaryDto>> GetNotificationsAsync(PaginationParams paging, string? status = null)
    {
        var query = _db.Notifications.AsQueryable();

        if (!string.IsNullOrEmpty(status) && Enum.TryParse<NotificationStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(n => n.Status == parsedStatus);
        }

        var totalCount = await query.CountAsync();
        var notifications = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((paging.PageNumber - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .Select(n => new NotificationSummaryDto
            {
                NotificationId = n.NotificationId,
                Title = n.Title,
                Message = n.Message,
                Type = n.Type.ToString(),
                Priority = n.Priority.ToString(),
                TargetAudience = n.TargetAudience,
                Status = n.Status.ToString(),
                ScheduledAt = n.ScheduledAt,
                SentAt = n.SentAt,
                CreatedAt = n.CreatedAt,
                RecipientCount = n.RecipientCount
            })
            .ToListAsync();

        return new PagedResponse<NotificationSummaryDto>
        {
            Data = notifications,
            Pagination = new PaginationMeta
            {
                Page = paging.PageNumber,
                PageSize = paging.PageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<NotificationDetailDto> GetNotificationByIdAsync(Guid notificationId)
    {
        var n = await _db.Notifications
            .Include(x => x.SentByAdmin)
            .FirstOrDefaultAsync(x => x.NotificationId == notificationId);

        if (n == null) throw new KeyNotFoundException($"Notification {notificationId} not found");

        return new NotificationDetailDto
        {
            NotificationId = n.NotificationId,
            Title = n.Title,
            Message = n.Message,
            Type = n.Type.ToString(),
            Priority = n.Priority.ToString(),
            TargetAudience = n.TargetAudience,
            Status = n.Status.ToString(),
            ScheduledAt = n.ScheduledAt,
            SentAt = n.SentAt,
            CreatedAt = n.CreatedAt,
            RecipientCount = n.RecipientCount,
            ExpiresAt = n.ExpiresAt,
            SentById = n.SentById,
            SentByName = n.SentByAdmin != null ? $"{n.SentByAdmin.FirstName} {n.SentByAdmin.LastName}" : null,
            MetadataJson = n.MetadataJson
        };
    }

    public async Task<NotificationDetailDto> CreateNotificationAsync(CreateNotificationDto dto, Guid adminId)
    {
        var type = Enum.TryParse<NotificationType>(dto.Type, true, out var t) ? t : NotificationType.SystemMessage;
        var priority = Enum.TryParse<NotificationPriority>(dto.Priority, true, out var p) ? p : NotificationPriority.Normal;

        var notification = new Models.Entities.Notification
        {
            NotificationId = Guid.NewGuid(),
            Title = dto.Title,
            Message = dto.Message,
            Type = type,
            Priority = priority,
            TargetAudience = dto.TargetAudience ?? "all",
            Status = NotificationStatus.Draft,
            ScheduledAt = dto.ScheduledAt,
            ExpiresAt = dto.ExpiresAt,
            MetadataJson = dto.MetadataJson,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync();

        if (dto.SendImmediately || (dto.ScheduledAt.HasValue && dto.ScheduledAt.Value <= DateTime.UtcNow))
        {
            await SendNotificationInternalAsync(notification, adminId);
        }

        return await GetNotificationByIdAsync(notification.NotificationId);
    }

    public async Task UpdateNotificationAsync(Guid notificationId, UpdateNotificationDto dto)
    {
        var n = await _db.Notifications.FindAsync(notificationId);
        if (n == null) throw new KeyNotFoundException("Notification not found");
        if (n.Status != NotificationStatus.Draft && n.Status != NotificationStatus.Scheduled)
            throw new InvalidOperationException("Can only update Draft or Scheduled notifications");

        n.Title = dto.Title;
        n.Message = dto.Message;
        
        if (Enum.TryParse<NotificationType>(dto.Type, true, out var t)) n.Type = t;
        if (Enum.TryParse<NotificationPriority>(dto.Priority, true, out var p)) n.Priority = p;
        
        n.TargetAudience = dto.TargetAudience;
        n.ScheduledAt = dto.ScheduledAt;
        n.ExpiresAt = dto.ExpiresAt;
        n.MetadataJson = dto.MetadataJson;
        n.UpdatedAt = DateTime.UtcNow;

        if (n.ScheduledAt.HasValue && n.ScheduledAt.Value > DateTime.UtcNow)
        {
            n.Status = NotificationStatus.Scheduled;
        }

        await _db.SaveChangesAsync();
    }

    public async Task DeleteNotificationAsync(Guid notificationId)
    {
        var n = await _db.Notifications.FindAsync(notificationId);
        if (n != null)
        {
            if (n.Status == NotificationStatus.Sent)
                throw new InvalidOperationException("Cannot delete sent notification");
                
            _db.Notifications.Remove(n);
            await _db.SaveChangesAsync();
        }
    }

    public async Task SendNotificationAsync(Guid notificationId)
    {
        var n = await _db.Notifications.FindAsync(notificationId);
        if (n == null) throw new KeyNotFoundException("Notification not found");
        
        // Use an empty guid or something for admin ID if none passed here, but our flow assumes admin ID for sending
        // The interface for SendNotification doesn't trace admin ID explicitly, let's keep it null in this standalone function
        await SendNotificationInternalAsync(n, null);
    }

    private async Task SendNotificationInternalAsync(Models.Entities.Notification n, Guid? adminId)
    {
        if (n.Status == NotificationStatus.Sent)
            throw new InvalidOperationException("Notification is already sent");

        n.Status = NotificationStatus.Sent;
        n.SentAt = DateTime.UtcNow;
        if (adminId.HasValue) n.SentById = adminId.Value;

        // Simulate determining recipient count
        n.RecipientCount = n.TargetAudience.ToLower() switch
        {
            "customers" => await _db.Users.CountAsync(u => u.Role == "customer" && u.IsActive),
            "keepers" => await _db.Users.CountAsync(u => u.Role == "keeper" && u.IsActive),
            _ => await _db.Users.CountAsync(u => u.IsActive)
        };

        await _db.SaveChangesAsync();

        // Broadcast to Firebase topics
        _ = Task.Run(async () =>
        {
            try
            {
                var topic = n.TargetAudience.ToLower() switch
                {
                    "customers" => "customers",
                    "keepers" => "keepers",
                    _ => "all"
                };

                var fcmMsg = new FirebaseAdmin.Messaging.Message()
                {
                    Topic = topic,
                    Notification = new FirebaseAdmin.Messaging.Notification()
                    {
                        Title = n.Title,
                        Body = n.Message
                    },
                    Data = n.MetadataJson != null ? new Dictionary<string, string> { { "payload", n.MetadataJson } } : null
                };

                try {
                    await FirebaseAdmin.Messaging.FirebaseMessaging.DefaultInstance.SendAsync(fcmMsg);
                    _logger.LogInformation("Delivered notification {Id} to topic {Topic}", n.NotificationId, topic);
                } catch (Exception ex) {
                    _logger.LogWarning(ex, "Firebase not fully configured or failed sending message, skipped. {Id}", n.NotificationId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Push error for notification {Id}", n.NotificationId);
            }
        });
    }

    public async Task<NotificationStatsDto> GetNotificationStatsAsync()
    {
        var totals = await _db.Notifications
            .GroupBy(n => n.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        return new NotificationStatsDto
        {
            TotalNotifications = totals.Sum(t => t.Count),
            SentNotifications = totals.Where(t => t.Status == NotificationStatus.Sent).Sum(t => t.Count),
            ScheduledNotifications = totals.Where(t => t.Status == NotificationStatus.Scheduled).Sum(t => t.Count),
            DraftNotifications = totals.Where(t => t.Status == NotificationStatus.Draft).Sum(t => t.Count)
        };
    }
}
