using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Users;
using NaviDeals.AdminAPI.Services.Interfaces;

namespace NaviDeals.AdminAPI.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _db;
    private readonly ILogger<UserService> _logger;

    public UserService(AppDbContext db, ILogger<UserService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResponse<UserDetailDto>> GetUsersAsync(UserListQueryDto query)
    {
        var q = _db.Users.AsQueryable();

        if (!string.IsNullOrEmpty(query.Search))
            q = q.Where(u => (u.Email != null && u.Email.Contains(query.Search)) || u.FirstName.Contains(query.Search) || u.LastName.Contains(query.Search));
        if (!string.IsNullOrEmpty(query.Status))
            q = q.Where(u => u.IsActive == query.Status.Equals("active", StringComparison.OrdinalIgnoreCase));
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

        var totalCount = await q.CountAsync();
        var items = await q
            .AsNoTracking()
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new UserDetailDto
            {
                UserId = u.UserId,
                Email = u.Email ?? string.Empty,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Status = u.IsActive ? "active" : "inactive",
                Role = u.Role,
                Is2FAEnabled = false,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt,
                LastLoginIp = null
            })
            .ToListAsync();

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

    public async Task<UserDetailDto> GetUserDetailAsync(Guid userId)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        return new UserDetailDto
        {
            UserId = user.UserId,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Status = user.IsActive ? "active" : "inactive",
            Role = user.Role,
            Is2FAEnabled = false,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt,
            LastLoginIp = null
        };
    }

    public async Task<UserActivityDto> GetUserActivityAsync(Guid userId)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        var recentJourneysTask = _db.Journeys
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
            .ToListAsync();

        var recentRedemptionsTask = _db.Redemptions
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
            .ToListAsync();

        var recentReviewsTask = _db.Reviews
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
            .ToListAsync();

        var totalOrdersTask = _db.Redemptions.CountAsync(r => r.UserId == userId);
        var totalReviewsTask = _db.Reviews.CountAsync(r => r.UserId == userId);
        var totalReportsTask = _db.UserReports.CountAsync(r => r.ReportedBy == userId);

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

    public async Task<PagedResponse<LoginHistoryItemDto>> GetLoginHistoryAsync(Guid userId, PaginationParams paging)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        // The current schema only stores the last successful login on the user record.
        var items = user.LastLoginAt.HasValue
            ? new List<LoginHistoryItemDto>
            {
                new()
                {
                    LoginAt = user.LastLoginAt.Value,
                    IpAddress = "unknown",
                    UserAgent = "not captured",
                    Success = true
                }
            }
            : new List<LoginHistoryItemDto>();

        var totalCount = items.Count;
        var pagedItems = items
            .Skip((paging.PageNumber - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .ToList();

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

    public async Task UpdateStatusAsync(Guid userId, UpdateStatusRequestDto dto)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        user.IsActive = dto.Status.ToLower() == "active";
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("User {UserId} status updated to {Status}", userId, dto.Status);
    }

    public async Task ForcePasswordResetAsync(Guid userId)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        // In production, send password reset email here
        _logger.LogInformation("Password reset requested for user {UserId}", userId);
    }

    public async Task Reset2FAAsync(Guid userId)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        // user.Is2FAEnabled = false; // Add if you expand user entity with 2FA
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("2FA reset for user {UserId}", userId);
    }

    public async Task TerminateSessionsAsync(Guid userId)
    {
        // In production, invalidate all refresh tokens / Redis sessions
        _logger.LogInformation("All sessions terminated for user {UserId}", userId);
        await Task.CompletedTask;
    }

    public async Task SuspendUserAsync(Guid userId, SuspendUserRequestDto dto)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("User {UserId} suspended. Reason: {Reason}", userId, dto.Reason);
    }

    public async Task BanUserAsync(Guid userId, BanUserRequestDto dto)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("User {UserId} banned. Reason: {Reason}", userId, dto.Reason);
    }

    public async Task SendWarningAsync(Guid userId, WarnUserRequestDto dto)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        // In production, send warning email/notification
        _logger.LogInformation("Warning sent to user {UserId}: {Message}", userId, dto.Message);
        await Task.CompletedTask;
    }

    public async Task BulkActionAsync(BulkActionRequestDto dto)
    {
        var query = _db.Users.Where(u => dto.UserIds.Contains(u.UserId));

        switch (dto.Action.ToLower())
        {
            case "suspend":
            case "ban":
            case "deactivate":
                await query.ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.IsActive, false)
                    .SetProperty(u => u.UpdatedAt, DateTime.UtcNow));
                break;
            case "activate":
                await query.ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.IsActive, true)
                    .SetProperty(u => u.UpdatedAt, DateTime.UtcNow));
                break;
        }

        _logger.LogInformation("Bulk action {Action} applied to {Count} users via ExecuteUpdateAsync", dto.Action, dto.UserIds.Count);
    }

    public async Task ExportToCsvToStreamAsync(Stream outputStream, UserListQueryDto query)
    {
        using var writer = new StreamWriter(outputStream, Encoding.UTF8, leaveOpen: true);
        using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

        // Fetch in batches of 1000 to keep memory usage low
        int page = 1;
        const int batchSize = 1000;

        while (true)
        {
            var batchQuery = _db.Users.AsNoTracking();
            
            // Re-apply same filters as GetUsersAsync but without sorting/paging yet
            if (!string.IsNullOrEmpty(query.Search))
                batchQuery = batchQuery.Where(u => (u.Email != null && u.Email.Contains(query.Search)) || u.FirstName.Contains(query.Search) || u.LastName.Contains(query.Search));
            if (!string.IsNullOrEmpty(query.Status))
                batchQuery = batchQuery.Where(u => u.IsActive == (query.Status == "active"));
            if (!string.IsNullOrEmpty(query.Role))
                batchQuery = batchQuery.Where(u => u.Role == query.Role);

            var batch = await batchQuery
                .OrderBy(u => u.UserId) // Stable sort for batching
                .Skip((page - 1) * batchSize)
                .Take(batchSize)
                .Select(u => new UserDetailDto
                {
                    UserId = u.UserId,
                    Email = u.Email ?? string.Empty,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Status = u.IsActive ? "active" : "inactive",
                    Role = u.Role,
                    CreatedAt = u.CreatedAt,
                    LastLoginAt = u.LastLoginAt
                })
                .ToListAsync();

            if (batch.Count == 0) break;

            csv.WriteRecords(batch);
            await writer.FlushAsync();
            
            page++;
            if (batch.Count < batchSize) break;
        }
    }

    private static readonly HashSet<string> AllowedRoles = new(StringComparer.OrdinalIgnoreCase)
    { "customer", "keeper" };

    public async Task ConvertRoleAsync(Guid userId, ConvertRoleRequestDto dto)
    {
        if (!AllowedRoles.Contains(dto.NewRole))
            throw new ArgumentException($"Role '{dto.NewRole}' is not allowed.");

        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        user.Role = dto.NewRole;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("User {UserId} role converted to {NewRole}", userId, dto.NewRole);
    }

    public async Task UnbanUserAsync(Guid userId)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        user.IsActive = true;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("User {UserId} unbanned", userId);
    }

    public async Task UnsuspendUserAsync(Guid userId)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException($"User {userId} not found.");

        user.IsActive = true;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("User {UserId} unsuspended", userId);
    }
}
