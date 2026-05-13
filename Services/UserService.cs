using System.Globalization;
using System.Text;
using CsvHelper;
using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.Data.Interfaces;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Users;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Models.Enums;
using NaviDeals.AdminAPI.Services.Interfaces;

namespace NaviDeals.AdminAPI.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _db;
    private readonly IRepository<User> _userRepo;
    private readonly IRepository<Redemption> _redemptionRepo;
    private readonly IRepository<Review> _reviewRepo;
    private readonly IRepository<Notification> _notificationRepo;
    private readonly IRepository<Journey> _journeyRepo;
    private readonly IRepository<UserReport> _reportRepo;
    private readonly IAuthService _authService;
    private readonly ILogger<UserService> _logger;

    public UserService(
        AppDbContext db,
        IRepository<User> userRepo,
        IRepository<Redemption> redemptionRepo,
        IRepository<Review> reviewRepo,
        IRepository<Notification> notificationRepo,
        IRepository<Journey> journeyRepo,
        IRepository<UserReport> reportRepo,
        IAuthService authService,
        ILogger<UserService> logger)
    {
        _db = db;
        _userRepo = userRepo;
        _redemptionRepo = redemptionRepo;
        _reviewRepo = reviewRepo;
        _notificationRepo = notificationRepo;
        _journeyRepo = journeyRepo;
        _reportRepo = reportRepo;
        _authService = authService;
        _logger = logger;
    }

    public async Task<PagedResponse<UserDetailDto>> GetUsersAsync(UserListQueryDto query, CancellationToken ct = default)
    {
        var q = _userRepo.Query().AsNoTracking();

        if (!string.IsNullOrEmpty(query.Search))
            q = q.Where(u => (u.Email != null && u.Email.Contains(query.Search)) || u.FirstName.Contains(query.Search) || u.LastName.Contains(query.Search));
        if (!string.IsNullOrEmpty(query.Status))
            q = ApplyStatusFilter(q, query.Status);
        if (!string.IsNullOrEmpty(query.Role))
            q = q.Where(u => u.Role.ToLower() == query.Role.ToLower());
        if (query.DateFrom.HasValue)
            q = q.Where(u => u.CreatedAt >= query.DateFrom.Value);
        if (query.DateTo.HasValue)
            q = q.Where(u => u.CreatedAt <= query.DateTo.Value);

        q = query.SortBy?.ToLower() switch
        {
            "email" => query.SortOrder == "asc" ? q.OrderBy(u => u.Email) : q.OrderByDescending(u => u.Email),
            "name" => query.SortOrder == "asc" ? q.OrderBy(u => u.FirstName) : q.OrderByDescending(u => u.FirstName),
            _ => query.SortOrder == "asc" ? q.OrderBy(u => u.CreatedAt) : q.OrderByDescending(u => u.CreatedAt)
        };

        var totalCount = await q.CountAsync(ct);
        var items = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new UserDetailDto
            {
                UserId = u.UserId,
                Email = u.Email ?? string.Empty,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Phone = u.PhoneNumber,
                AvatarUrl = u.ProfilePhotoUrl,
                Status = MapStatus(u),
                Role = u.Role,
                Is2FAEnabled = false,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt,
                LastLoginIp = u.LastLoginIp
            })
            .ToListAsync(ct);

        return new PagedResponse<UserDetailDto>
        {
            Data = items,
            Pagination = new PaginationMeta
            {
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<UserDetailDto> GetUserDetailAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        var totalOrdersTask = _redemptionRepo.Query().CountAsync(r => r.UserId == userId, ct);
        var totalReviewsTask = _reviewRepo.Query().CountAsync(r => r.UserId == userId, ct);
        var warningCountTask = _notificationRepo.Query().CountAsync(n =>
            n.UserId == userId &&
            n.Type == NaviDeals.AdminAPI.Models.Enums.NotificationType.SystemMessage, ct);

        await Task.WhenAll(totalOrdersTask, totalReviewsTask, warningCountTask);

        return new UserDetailDto
        {
            UserId = user.UserId,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Phone = user.PhoneNumber,
            AvatarUrl = user.ProfilePhotoUrl,
            Status = MapStatus(user),
            Role = user.Role,
            Is2FAEnabled = false,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            LastLoginIp = user.LastLoginIp,
            TotalOrders = totalOrdersTask.Result,
            TotalReviews = totalReviewsTask.Result,
            WarningCount = warningCountTask.Result
        };
    }

    public async Task<UserActivityDto> GetUserActivityAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userRepo.Query().AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        var recentJourneysTask = _journeyRepo.Query()
            .AsNoTracking()
            .Where(j => j.UserId == userId)
            .OrderByDescending(j => j.StartTime)
            .Take(10)
            .Select(j => new ActivityItemDto
            {
                Type = "journey",
                Description = $"Journey started from {j.StartName ?? "Unknown"}",
                Timestamp = j.StartTime
            })
            .ToListAsync(ct);

        var recentRedemptionsTask = _redemptionRepo.Query()
            .AsNoTracking()
            .Include(r => r.Offer)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.RedeemedAt)
            .Take(10)
            .Select(r => new ActivityItemDto
            {
                Type = "redemption",
                Description = $"Redeemed offer {(r.Offer != null ? r.Offer.Title : r.OfferId.ToString())}",
                Timestamp = r.RedeemedAt
            })
            .ToListAsync(ct);

        var recentReviewsTask = _reviewRepo.Query()
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Take(10)
            .Select(r => new ActivityItemDto
            {
                Type = "review",
                Description = $"Submitted a {r.Rating}-star review",
                Timestamp = r.CreatedAt
            })
            .ToListAsync(ct);

        var totalOrdersTask = _redemptionRepo.Query().CountAsync(r => r.UserId == userId, ct);
        var totalReviewsTask = _reviewRepo.Query().CountAsync(r => r.UserId == userId, ct);
        var totalReportsTask = _reportRepo.Query().CountAsync(r => r.ReportedBy == userId, ct);

        await Task.WhenAll(
            recentJourneysTask,
            recentRedemptionsTask,
            recentReviewsTask,
            totalOrdersTask,
            totalReviewsTask,
            totalReportsTask);

        var recentActivities = (await recentJourneysTask)
            .Concat(await recentRedemptionsTask)
            .Concat(await recentReviewsTask)
            .OrderByDescending(activity => activity.Timestamp)
            .Take(20)
            .ToList();

        return new UserActivityDto
        {
            UserId = userId,
            LastActiveAt = recentActivities.FirstOrDefault()?.Timestamp ?? user.LastLoginAt,
            RecentActivities = recentActivities,
            TotalOrders = await totalOrdersTask,
            TotalReviews = await totalReviewsTask,
            TotalReports = await totalReportsTask
        };
    }

    public async Task<PagedResponse<LoginHistoryItemDto>> GetLoginHistoryAsync(Guid userId, PaginationParams paging, CancellationToken ct = default)
    {
        var user = await _userRepo.Query().AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        var loginEventsQuery = _db.RefreshTokens
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt);

        var totalCount = await loginEventsQuery.CountAsync(ct);
        var pagedItems = await loginEventsQuery
            .Skip((paging.PageNumber - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .Select(t => new LoginHistoryItemDto
            {
                LoginAt = t.CreatedAt,
                IpAddress = t.CreatedByIp ?? string.Empty,
                UserAgent = null,
                Location = null,
                Success = true
            })
            .ToListAsync(ct);

        return new PagedResponse<LoginHistoryItemDto>
        {
            Data = pagedItems,
            Pagination = new PaginationMeta
            {
                Page = paging.PageNumber,
                PageSize = paging.PageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task UpdateStatusAsync(Guid userId, UpdateStatusRequestDto dto, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        ApplyUserStatus(user, dto.Status, dto.Reason, null);
        _userRepo.Update(user);

        if (user.Status != UserStatus.Active)
        {
            await RevokeActiveTokensAsync(userId, ct);
        }

        await _userRepo.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} status updated to {Status}", userId, dto.Status);
    }

    public async Task ForcePasswordResetAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        if (string.IsNullOrWhiteSpace(user.Email))
        {
            throw new InvalidOperationException("User does not have an email address for password reset.");
        }

        await RevokeActiveTokensAsync(userId, ct);
        await _userRepo.SaveChangesAsync(ct);
        await _authService.ForgotPasswordAsync(user.Email);
        _logger.LogInformation("Password reset requested for user {UserId}", userId);
    }

    public async Task Reset2FAAsync(Guid userId, CancellationToken ct = default)
    {
        _ = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        throw new NotSupportedException("User two-factor authentication reset is not available because user 2FA is not persisted in this deployment.");
    }

    public async Task TerminateSessionsAsync(Guid userId, CancellationToken ct = default)
    {
        _ = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        await RevokeActiveTokensAsync(userId, ct);
        await _userRepo.SaveChangesAsync(ct);
        _logger.LogInformation("All sessions terminated for user {UserId}", userId);
    }

    public async Task SuspendUserAsync(Guid userId, SuspendUserRequestDto dto, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        ApplyUserStatus(
            user,
            UserStatus.Suspended.ToString(),
            dto.Reason,
            dto.DurationDays.HasValue ? DateTime.UtcNow.AddDays(dto.DurationDays.Value) : null);
        _userRepo.Update(user);
        await RevokeActiveTokensAsync(userId, ct);
        await _userRepo.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} suspended. Reason: {Reason}", userId, dto.Reason);
    }

    public async Task BanUserAsync(Guid userId, BanUserRequestDto dto, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        ApplyUserStatus(user, UserStatus.Banned.ToString(), dto.Reason, null);
        _userRepo.Update(user);
        await RevokeActiveTokensAsync(userId, ct);
        await _userRepo.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} banned. Reason: {Reason}", userId, dto.Reason);
    }

    public async Task SendWarningAsync(Guid userId, WarnUserRequestDto dto, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        var notification = new Notification
        {
            UserId = userId,
            Title = "Account warning",
            Message = dto.Message,
            Type = NotificationType.SystemMessage,
            Priority = MapPriority(dto.Severity),
            TargetAudience = user.Role,
            Status = NotificationStatus.Sent,
            RecipientCount = 1,
            SentAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _notificationRepo.AddAsync(notification, ct);
        await _notificationRepo.SaveChangesAsync(ct);
        _logger.LogInformation("Warning sent to user {UserId}: {Message}", userId, dto.Message);
    }

    public async Task BulkActionAsync(BulkActionRequestDto dto, CancellationToken ct = default)
    {
        foreach (var userId in dto.UserIds)
        {
            var user = await _userRepo.GetByIdAsync(userId, ct);
            if (user != null)
            {
                switch (dto.Action.Trim().ToLowerInvariant())
                {
                    case "activate":
                        ApplyUserStatus(user, UserStatus.Active.ToString(), dto.Reason, null);
                        break;
                    case "deactivate":
                        ApplyUserStatus(user, UserStatus.Deactivated.ToString(), dto.Reason, null);
                        break;
                    case "suspend":
                        ApplyUserStatus(user, UserStatus.Suspended.ToString(), dto.Reason, null);
                        break;
                    case "ban":
                        ApplyUserStatus(user, UserStatus.Banned.ToString(), dto.Reason, null);
                        break;
                    default:
                        throw new ArgumentException($"Unsupported bulk action '{dto.Action}'.");
                }

                _userRepo.Update(user);
            }
        }

        foreach (var affectedUserId in dto.UserIds.Distinct())
        {
            if (!dto.Action.Equals("activate", StringComparison.OrdinalIgnoreCase))
            {
                await RevokeActiveTokensAsync(affectedUserId, ct);
            }
        }

        await _userRepo.SaveChangesAsync(ct);
        _logger.LogInformation("Bulk action {Action} applied to {Count} users", dto.Action, dto.UserIds.Count);
    }

    public async Task ExportToCsvToStreamAsync(Stream outputStream, UserListQueryDto query, CancellationToken ct = default)
    {
        using var writer = new StreamWriter(outputStream, Encoding.UTF8, leaveOpen: true);
        using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

        int page = 1;
        const int batchSize = 1000;

        while (true)
        {
            var batchQuery = _userRepo.Query().AsNoTracking();
            
            if (!string.IsNullOrEmpty(query.Search))
                batchQuery = batchQuery.Where(u => (u.Email != null && u.Email.Contains(query.Search)) || u.FirstName.Contains(query.Search) || u.LastName.Contains(query.Search));
            if (!string.IsNullOrEmpty(query.Status))
                batchQuery = ApplyStatusFilter(batchQuery, query.Status);
            if (!string.IsNullOrEmpty(query.Role))
                batchQuery = batchQuery.Where(u => u.Role == query.Role);

            var batch = await batchQuery
                .OrderBy(u => u.UserId)
                .Skip((page - 1) * batchSize)
                .Take(batchSize)
                .Select(u => new UserDetailDto
                {
                    UserId = u.UserId,
                    Email = u.Email ?? string.Empty,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Status = MapStatus(u),
                    Role = u.Role,
                    CreatedAt = u.CreatedAt,
                    LastLoginAt = u.LastLoginAt,
                    LastLoginIp = u.LastLoginIp
                })
                .ToListAsync(ct);

            if (batch.Count == 0) break;

            csv.WriteRecords(batch);
            await writer.FlushAsync();
            
            page++;
            if (batch.Count < batchSize) break;
        }
    }

    private static readonly HashSet<string> AllowedRoles = new(StringComparer.OrdinalIgnoreCase)
    { "customer", "keeper" };

    public async Task ConvertRoleAsync(Guid userId, ConvertRoleRequestDto dto, CancellationToken ct = default)
    {
        if (!AllowedRoles.Contains(dto.NewRole))
            throw new ArgumentException($"Role '{dto.NewRole}' is not allowed.");

        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        user.Role = dto.NewRole;
        user.UpdatedAt = DateTime.UtcNow;
        _userRepo.Update(user);
        await _userRepo.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} role converted to {NewRole}", userId, dto.NewRole);
    }

    public async Task UnbanUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        ApplyUserStatus(user, UserStatus.Active.ToString(), null, null);
        _userRepo.Update(user);
        await _userRepo.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} unbanned", userId);
    }

    public async Task UnsuspendUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _userRepo.GetByIdAsync(userId, ct)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        ApplyUserStatus(user, UserStatus.Active.ToString(), null, null);
        _userRepo.Update(user);
        await _userRepo.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} unsuspended", userId);
    }

    private static IQueryable<User> ApplyStatusFilter(IQueryable<User> query, string status)
    {
        return status.Trim().ToLowerInvariant() switch
        {
            "active" => query.Where(u => u.Status == UserStatus.Active && u.IsActive),
            "inactive" => query.Where(u => !u.IsActive || u.Status == UserStatus.Deactivated),
            "suspended" => query.Where(u => u.Status == UserStatus.Suspended),
            "banned" => query.Where(u => u.Status == UserStatus.Banned),
            "pending" or "pendingverification" => query.Where(u => u.Status == UserStatus.PendingVerification),
            _ => query
        };
    }

    private static string MapStatus(User user)
    {
        return user.Status switch
        {
            UserStatus.Active when user.IsActive => "Active",
            UserStatus.Suspended => "Suspended",
            UserStatus.Banned => "Banned",
            UserStatus.PendingVerification => "PendingVerification",
            UserStatus.Deactivated => "Inactive",
            _ when !user.IsActive => "Inactive",
            _ => user.Status.ToString()
        };
    }

    private static void ApplyUserStatus(User user, string statusValue, string? reason, DateTime? suspendedUntil)
    {
        var normalizedStatus = statusValue.Trim().ToLowerInvariant() switch
        {
            "inactive" => nameof(UserStatus.Deactivated),
            _ => statusValue
        };

        if (!Enum.TryParse<UserStatus>(normalizedStatus, true, out var status))
        {
            throw new ArgumentException($"Unsupported user status '{statusValue}'.");
        }

        user.Status = status;
        user.IsActive = status == UserStatus.Active;
        user.StatusReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        user.SuspendedUntil = status == UserStatus.Suspended ? suspendedUntil : null;
        user.StatusChangedAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
    }

    private static NotificationPriority MapPriority(string? severity)
    {
        return severity?.Trim().ToLowerInvariant() switch
        {
            "critical" => NotificationPriority.Critical,
            "high" => NotificationPriority.High,
            "low" => NotificationPriority.Low,
            _ => NotificationPriority.Normal
        };
    }

    private async Task RevokeActiveTokensAsync(Guid userId, CancellationToken ct)
    {
        var tokens = await _db.RefreshTokens
            .Where(t => t.UserId == userId && !t.IsUsed && !t.IsRevoked)
            .ToListAsync(ct);

        foreach (var token in tokens)
        {
            token.IsRevoked = true;
        }
    }
}
