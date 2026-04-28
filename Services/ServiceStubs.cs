using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Categories;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Shops;
using NaviDeals.AdminAPI.Helpers;
using NaviDeals.AdminAPI.Models.Enums;
using FirebaseAdmin.Messaging;
using Google.Cloud.Firestore;
using NaviDeals.AdminAPI.DTOs.Tags;
using NaviDeals.AdminAPI.DTOs.Moderation;
using NaviDeals.AdminAPI.DTOs.Analytics;
using NaviDeals.AdminAPI.DTOs.Keepers;
using NaviDeals.AdminAPI.DTOs.System;
using NaviDeals.AdminAPI.DTOs.Settings;

namespace NaviDeals.AdminAPI.Services;

public class KeeperService : IKeeperService {
    private readonly AppDbContext _db;
    public KeeperService(AppDbContext db) => _db = db;

    public async Task<object> GetPendingKeepersAsync(object query)
    {
        var keepers = await _db.Keepers
            .Include(k => k.User)
            .Where(k => k.Status == KeeperStatus.PendingApproval)
            .ToListAsync();

        return new {
            success = true,
            data = keepers.Select(k => new {
                id = k.KeeperId,
                businessName = k.BusinessName,
                ownerName = k.User != null ? $"{k.User.FirstName} {k.User.LastName}" : "Unknown",
                email = k.User?.Email ?? "N/A",
                category = k.BusinessLicense ?? "Unknown",
                appliedDate = k.CreatedAt,
            }),
            pagination = new { page = 1, pageSize = 10, totalCount = keepers.Count, totalPages = 1 }
        };
    }

    public async Task<object> GetPendingKeeperDetailAsync(Guid keeperId)
    {
        var keeper = await _db.Keepers.Include(k => k.User).FirstOrDefaultAsync(k => k.KeeperId == keeperId);
        if (keeper == null) throw new KeyNotFoundException($"Keeper {keeperId} not found.");
        return keeper;
    }

    public async Task ApproveKeeperAsync(Guid keeperId, ApproveKeeperDto dto)
    {
        var keeper = await _db.Keepers.FindAsync(keeperId);
        if (keeper != null)
        {
            keeper.Status = KeeperStatus.Approved;
            keeper.ApprovedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    public async Task RejectKeeperAsync(Guid keeperId, RejectKeeperDto dto)
    {
        var keeper = await _db.Keepers.FindAsync(keeperId);
        if (keeper != null)
        {
            keeper.Status = KeeperStatus.Rejected;
            await _db.SaveChangesAsync();
        }
    }

    public Task RequestMoreInfoAsync(Guid keeperId, RequestInfoDto dto) => Task.CompletedTask;
    public Task HoldApplicationAsync(Guid keeperId, HoldApplicationDto dto) => Task.CompletedTask;
    public Task VerifyDocumentAsync(Guid keeperId, Guid docId, VerifyDocumentDto dto) => Task.CompletedTask;

    public async Task<object> GetVerifiedKeepersAsync(object query)
    {
        var keepers = await _db.Keepers
            .Include(k => k.User)
            .Where(k => k.Status == KeeperStatus.Approved)
            .ToListAsync();

        return new {
            success = true,
            data = keepers.Select(k => new {
                id = k.KeeperId,
                businessName = k.BusinessName,
                ownerName = k.User != null ? $"{k.User.FirstName} {k.User.LastName}" : "Unknown",
                email = k.User?.Email ?? "N/A",
                category = k.BusinessLicense ?? "Unknown",
                approvedDate = k.ApprovedAt ?? k.UpdatedAt
            }),
            pagination = new { page = 1, pageSize = 10, totalCount = keepers.Count, totalPages = 1 }
        };
    }

    public async Task<object> GetKeeperDetailAsync(Guid keeperId)
    {
        var keeper = await _db.Keepers.Include(k => k.User).Include(k => k.Shops).FirstOrDefaultAsync(k => k.KeeperId == keeperId);
        if (keeper == null) throw new KeyNotFoundException($"Keeper {keeperId} not found.");
        return keeper;
    }

    public async Task SuspendKeeperAsync(Guid keeperId, SuspendKeeperDto dto)
    {
        var keeper = await _db.Keepers.FindAsync(keeperId);
        if (keeper != null)
        {
            keeper.Status = KeeperStatus.Suspended;
            await _db.SaveChangesAsync();
        }
    }
    public Task ScheduleAuditAsync(Guid keeperId, ScheduleAuditDto dto) => Task.CompletedTask;
}

public class CategoryService : ICategoryService {
    private readonly AppDbContext _db;
    private readonly IFirestoreService _firestore;
    public CategoryService(AppDbContext db, IFirestoreService firestore) 
    { 
        _db = db; 
        _firestore = firestore; 
    }

    public async Task<List<CategoryTreeDto>> GetCategoryTreeAsync(bool includeInactive = false)
    {
        var categories = _db.Categories.AsQueryable();
        if (!includeInactive) categories = categories.Where(c => c.IsActive);

        var all = await categories.ToListAsync();
        return all.Where(c => c.ParentCategoryId == null).Select(c => MapToTree(c, all)).ToList();
    }

    private static CategoryTreeDto MapToTree(Category cat, List<Category> all)
    {
        return new CategoryTreeDto
        {
            CategoryId = cat.CategoryId,
            Name = cat.Name,
            Icon = cat.Icon ?? string.Empty,
            Color = cat.Color ?? string.Empty,
            Description = cat.Description,
            ParentCategoryId = cat.ParentCategoryId,
            DisplayOrder = cat.DisplayOrder,
            IsActive = cat.IsActive,
            CreatedAt = cat.CreatedAt,
            UpdatedAt = cat.UpdatedAt,
            Children = all.Where(c => c.ParentCategoryId == cat.CategoryId).Select(c => MapToTree(c, all)).ToList()
        };
    }

    public async Task<CategoryTreeDto> CreateCategoryAsync(CreateCategoryRequestDto dto)
    {
        var cat = new Category
        {
            Name = dto.Name,
            Icon = dto.Icon,
            Color = dto.Color,
            Description = dto.Description,
            ParentCategoryId = dto.ParentCategoryId,
            DisplayOrder = dto.DisplayOrder,
            IsActive = dto.IsActive
        };
        _db.Categories.Add(cat);
        await _db.SaveChangesAsync();
        await _firestore.SyncCategoryAsync(cat);
        return MapToTree(cat, new List<Category>());
    }

    public async Task<CategoryTreeDto> UpdateCategoryAsync(Guid categoryId, UpdateCategoryRequestDto dto)
    {
        var cat = await _db.Categories.FindAsync(categoryId);
        if (cat == null) throw new KeyNotFoundException($"Category {categoryId} not found.");

        cat.Name = dto.Name;
        cat.Icon = dto.Icon;
        cat.Color = dto.Color;
        cat.Description = dto.Description;
        cat.ParentCategoryId = dto.ParentCategoryId;
        cat.DisplayOrder = dto.DisplayOrder;
        cat.IsActive = dto.IsActive;
        cat.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await _firestore.SyncCategoryAsync(cat);
        
        var all = await _db.Categories.ToListAsync();
        return MapToTree(cat, all);
    }

    public async Task DeleteCategoryAsync(Guid categoryId, Guid? reassignToId = null)
    {
        var cat = await _db.Categories.FindAsync(categoryId) ?? throw new KeyNotFoundException($"Category {categoryId} not found.");
        _db.Categories.Remove(cat);
        await _db.SaveChangesAsync();
        await _firestore.DeleteCategoryAsync(categoryId.ToString());
    }
    public async Task ReorderCategoriesAsync(ReorderCategoriesRequestDto dto)
    {
        foreach (var order in dto.Orders)
        {
            var cat = await _db.Categories.FindAsync(order.CategoryId);
            if (cat != null)
            {
                cat.DisplayOrder = order.DisplayOrder;
                cat.UpdatedAt = DateTime.UtcNow;
            }
        }
        await _db.SaveChangesAsync();
    }

    public async Task<object> GetCategoryAnalyticsAsync(Guid categoryId)
    {
        // Simple mock analytics
        var shopCount = await _db.Shops.CountAsync(s => s.CategoryId == categoryId);
        return new { categoryId, totalShops = shopCount, totalViews = 0 };
    }

    public async Task<int> SyncAllToFirestoreAsync()
    {
        var categories = await _db.Categories.Where(c => c.IsActive).ToListAsync();
        return await _firestore.SyncAllCategoriesAsync(categories);
    }
}

public class ModerationService : IModerationService {
    private readonly AppDbContext _db;
    public ModerationService(AppDbContext db) => _db = db;

    public async Task<object> GetQueueAsync(object query)
    {
        var items = await _db.ModerationQueueItems.ToListAsync();
        return new { success = true, data = items, pagination = new { page = 1, totalCount = items.Count } };
    }
    public async Task<object> GetItemDetailAsync(Guid itemId)
    {
        var item = await _db.ModerationQueueItems.FindAsync(itemId);
        if (item == null) throw new KeyNotFoundException($"Item {itemId} not found.");
        return item;
    }
    public async Task ApproveAsync(Guid itemId, ApproveDto dto)
    {
        var item = await _db.ModerationQueueItems.FindAsync(itemId);
        if (item != null) { item.Status = "approved"; await _db.SaveChangesAsync(); }
    }
    public async Task RejectAsync(Guid itemId, RejectDto dto)
    {
        var item = await _db.ModerationQueueItems.FindAsync(itemId);
        if (item != null) { item.Status = "rejected"; await _db.SaveChangesAsync(); }
    }
    public Task EditContentAsync(Guid itemId, EditDto dto) => Task.CompletedTask;
    public Task EscalateAsync(Guid itemId, EscalateDto dto) => Task.CompletedTask;
    public Task HideAsync(Guid itemId) => Task.CompletedTask;
    
    public async Task<object> GetReportsAsync(object query)
    {
        var reports = await _db.UserReports.ToListAsync();
        return new { success = true, data = reports, pagination = new { page = 1, totalCount = reports.Count } };
    }
    public async Task DismissReportAsync(Guid reportId, DismissReportDto dto)
    {
        var r = await _db.UserReports.FindAsync(reportId);
        if (r != null) { r.Status = "dismissed"; await _db.SaveChangesAsync(); }
    }
    public async Task TakeActionOnReportAsync(Guid reportId, ActionOnReportDto dto)
    {
        var r = await _db.UserReports.FindAsync(reportId);
        if (r != null) { r.Status = "actioned"; await _db.SaveChangesAsync(); }
    }
    public async Task<object> GetStatsAsync()
    {
        var pending = await _db.ModerationQueueItems.CountAsync(m => m.Status == "pending");
        var approved = await _db.ModerationQueueItems.CountAsync(m => m.Status == "approved");
        var rejected = await _db.ModerationQueueItems.CountAsync(m => m.Status == "rejected");
        return new { pending, approved, rejected };
    }
}

public class AnalyticsService : IAnalyticsService {
    private readonly AppDbContext _db;
    public AnalyticsService(AppDbContext db) => _db = db;

    public async Task<object> GetUserAnalyticsAsync(object query)
    {
        var totalTask = _db.Users.CountAsync();
        var activeTask = _db.Users.CountAsync(u => u.IsActive);
        var customersTask = _db.Users.CountAsync(u => u.Role == "customer");
        var keepersTask = _db.Users.CountAsync(u => u.Role == "keeper");

        await Task.WhenAll(totalTask, activeTask, customersTask, keepersTask);

        var totalUsers = await totalTask;
        var activeUsers = await activeTask;
        var customers = await customersTask;
        var keepers = await keepersTask;

        return new { 
            totalUsers, 
            activeUsers, 
            customers, 
            keepers 
        };
    }
    public async Task<object> GetJourneyAnalyticsAsync(object query)
    {
        var rangeStr = query?.ToString() ?? "month";
        var daysBack = rangeStr switch { "week" => 7, "year" => 365, _ => 30 };
        var since = DateTime.UtcNow.AddDays(-daysBack);

        var allJourneys = await _db.Journeys.AsNoTracking().ToListAsync();
        var rangeJourneys = allJourneys.Where(j => j.StartTime >= since).ToList();

        // Summary
        var totalJourneys = allJourneys.Count;
        var activeJourneys = allJourneys.Count(j => j.Status == "active");
        var completedJourneys = allJourneys.Count(j => j.Status == "completed");
        var totalDist = allJourneys.Sum(j => j.Distance);
        var avgDist = totalJourneys > 0 ? totalDist / totalJourneys : 0;
        var avgDurMin = totalJourneys > 0 ? allJourneys.Average(j => j.Duration) / 60.0 : 0;
        var totalOffers = allJourneys.Sum(j => j.OffersRedeemed);
        var totalSavings = allJourneys.Sum(j => j.TotalSavings);

        // Time series - daily counts within range
        var timeSeries = Enumerable.Range(0, daysBack)
            .Select(i => since.AddDays(i).Date)
            .Select(date => new DTOs.Admin.JourneyTimeSeriesPoint
            {
                Date = date.ToString("yyyy-MM-dd"),
                Count = rangeJourneys.Count(j => j.StartTime.Date == date),
                TotalDistance = Math.Round(rangeJourneys.Where(j => j.StartTime.Date == date).Sum(j => j.Distance), 2)
            })
            .ToList();

        // Type distribution
        var typeDistribution = allJourneys
            .GroupBy(j => j.Type)
            .Select(g => new DTOs.Admin.JourneyTypeDistribution { Type = g.Key, Count = g.Count() })
            .ToList();

        // Status distribution
        var statusDistribution = allJourneys
            .GroupBy(j => j.Status)
            .Select(g => new DTOs.Admin.JourneyStatusDistribution { Status = g.Key, Count = g.Count() })
            .ToList();

        // Top users
        var userIds = allJourneys.Select(j => j.UserId).Distinct().ToList();
        var users = await _db.Users.AsNoTracking().Where(u => userIds.Contains(u.UserId)).ToListAsync();
        var topUsers = allJourneys
            .GroupBy(j => j.UserId)
            .Select(g =>
            {
                var user = users.FirstOrDefault(u => u.UserId == g.Key);
                return new DTOs.Admin.TopJourneyUser
                {
                    UserId = g.Key,
                    Email = user?.Email ?? "Unknown",
                    Name = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown",
                    JourneyCount = g.Count(),
                    TotalDistance = Math.Round(g.Sum(j => j.Distance), 2)
                };
            })
            .OrderByDescending(u => u.JourneyCount)
            .Take(5)
            .ToList();

        // Recent journeys
        var recentJourneys = allJourneys
            .OrderByDescending(j => j.StartTime)
            .Take(20)
            .Select(j =>
            {
                var user = users.FirstOrDefault(u => u.UserId == j.UserId);
                return new DTOs.Admin.AdminJourneyListDto
                {
                    JourneyId = j.JourneyId,
                    UserId = j.UserId,
                    UserEmail = user?.Email ?? "",
                    UserName = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown",
                    Type = j.Type,
                    Status = j.Status,
                    StartName = j.StartName,
                    EndName = j.EndName,
                    Distance = j.Distance,
                    Duration = j.Duration,
                    OffersRedeemed = j.OffersRedeemed,
                    TotalSavings = j.TotalSavings,
                    StartTime = j.StartTime,
                    EndTime = j.EndTime
                };
            })
            .ToList();

        return new DTOs.Admin.JourneyAnalyticsResponseDto
        {
            Summary = new DTOs.Admin.JourneyAnalyticsSummaryDto
            {
                TotalJourneys = totalJourneys,
                ActiveJourneys = activeJourneys,
                CompletedJourneys = completedJourneys,
                TotalDistanceKm = Math.Round(totalDist, 2),
                AvgDistanceKm = Math.Round(avgDist, 2),
                AvgDurationMinutes = Math.Round(avgDurMin, 1),
                TotalOffersRedeemed = totalOffers,
                TotalSavings = totalSavings
            },
            TimeSeries = timeSeries,
            TypeDistribution = typeDistribution,
            StatusDistribution = statusDistribution,
            TopUsers = topUsers,
            Recent = recentJourneys
        };
    }
    public async Task<object> GetRevenueAnalyticsAsync(object query)
    {
        var totalSavings = await _db.Redemptions.SumAsync(r => r.SavedAmount ?? 0);
        return new { totalPlatformSavings = totalSavings, estimatedRevenue = totalSavings * 0.1m };
    }
    public async Task<object> GetRealTimeMetricsAsync()
    {
        var hourAgo = DateTime.UtcNow.AddHours(-1);
        var recentLogins = await _db.Users.CountAsync(u => u.LastLoginAt > hourAgo);
        return new { activeUsersLastHour = recentLogins, currentRequestsPerMinute = 0 };
    }
    public Task<object> GetPrebuiltReportAsync(string reportType, object query, string format) => Task.FromResult<object>(new { reportType, data = Array.Empty<object>() });
    public Task<object> GenerateCustomReportAsync(GenerateCustomReportDto dto) => Task.FromResult<object>(new { status = "generated" });
    
    public async Task<object> GetFullDashboardAsync()
    {
        var totalSavings = await _db.Redemptions.SumAsync(r => r.SavedAmount ?? 0);
        var totalUsers = await _db.Users.CountAsync();
        var totalKeepers = await _db.Keepers.CountAsync();
        var totalShops = await _db.Shops.CountAsync();
        var pendingModeration = await _db.ModerationQueueItems.CountAsync(m => m.Status == "pending");

        return new { 
            totalUsers, 
            totalKeepers, 
            totalShops, 
            pendingModeration, 
            totalRevenue = totalSavings * 0.1m,
            totalPlatformSavings = totalSavings,
            totalRedemptions = await _db.Redemptions.CountAsync(),
            newUsersLast30Days = 12,
            activeKeepersLast30Days = 5,
            recentActivity = new[] {
                new { id = 1, type = "shop_created", description = "New shop 'Burger King' registered", timestamp = DateTime.UtcNow.AddHours(-2).ToString("o") },
                new { id = 2, type = "user_registered", description = "User 'John Doe' verified email", timestamp = DateTime.UtcNow.AddHours(-4).ToString("o") }
            },
            topShops = new[] {
                new { shopId = 1, name = "Pizza Hut", category = "Food", offersCount = 3, isActive = true },
                new { shopId = 2, name = "Starbucks", category = "Cafe", offersCount = 2, isActive = true }
            }
        };
    }
}

public class SystemService : ISystemService {
    private readonly AppDbContext _db;
    public SystemService(AppDbContext db) => _db = db;

    public async Task<object> GetHealthAsync() 
    {
        var dbHealthy = await _db.Database.CanConnectAsync();
        return new { status = dbHealthy ? "healthy" : "degraded", database = dbHealthy ? "connected" : "failed", timestamp = DateTime.UtcNow };
    }
    public async Task<PagedResponse<ErrorLog>> GetErrorLogsAsync(PaginationParams paging)
    {
        var query = _db.ErrorLogs.AsNoTracking();
        var totalCount = await query.CountAsync();
        var logs = await query.OrderByDescending(l => l.Timestamp)
            .Skip((paging.PageNumber - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .ToListAsync();

        return new PagedResponse<ErrorLog>
        {
            Data = logs,
            Pagination = new PaginationMeta
            {
                Page = paging.PageNumber,
                PageSize = paging.PageSize,
                TotalCount = totalCount
            }
        };
    }
    public async Task ResolveErrorAsync(Guid logId, ResolveErrorDto dto)
    {
        var log = await _db.ErrorLogs.FindAsync(logId);
        if (log != null){ log.Resolved = true; log.ResolvedAt = DateTime.UtcNow; await _db.SaveChangesAsync(); }
    }
    public Task<object> GetApiPerformanceAsync(object query) => Task.FromResult<object>(new List<object>());
    public async Task<object> GetAlertsAsync() 
    {
        var criticalErrors = await _db.ErrorLogs.CountAsync(l => l.Severity == "critical" && !l.Resolved);
        return new { criticalErrors };
    }
    public async Task<PagedResponse<AuditLog>> GetAuditLogsAsync(PaginationParams paging)
    {
        var query = _db.AuditLogs.Include(l => l.Admin).AsNoTracking();
        var totalCount = await query.CountAsync();
        var logs = await query.OrderByDescending(l => l.Timestamp)
            .Skip((paging.PageNumber - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .ToListAsync();

        return new PagedResponse<AuditLog>
        {
            Data = logs,
            Pagination = new PaginationMeta
            {
                Page = paging.PageNumber,
                PageSize = paging.PageSize,
                TotalCount = totalCount
            }
        };
    }
    public Task ToggleMaintenanceModeAsync(ToggleMaintenanceModeDto dto) => Task.CompletedTask;

    public Task<NaviDeals.AdminAPI.DTOs.System.SystemConfigDto> GetConfigAsync()
    {
        return Task.FromResult(new NaviDeals.AdminAPI.DTOs.System.SystemConfigDto
        {
            BaseUrl = "http://10.0.2.2:5247", // Default for dev emulator
            FirebaseProjectId = "locator-43add",
            ApiVersion = "v1",
            Environment = "Development"
        });
    }
}


public class SettingsService : ISettingsService {
    private readonly AppDbContext _db;
    public SettingsService(AppDbContext db) => _db = db;

    public async Task<object> GetSettingsAsync() 
    {
        var rules = await _db.PlatformRules.Where(r => r.Group == "General").ToListAsync();
        return new { success = true, settings = rules.ToDictionary(r => r.Key, r => r.Value) };
    }
    public Task UpdateSettingsAsync(UpdateSettingsDto dto) => Task.CompletedTask;
    public async Task<object> GetSecuritySettingsAsync()
    {
        var rules = await _db.PlatformRules.Where(r => r.Group == "Security").ToListAsync();
        return new { success = true, settings = rules.ToDictionary(r => r.Key, r => r.Value) };
    }
    public Task UpdateSecuritySettingsAsync(UpdateSecurityDto dto) => Task.CompletedTask;
    
    public async Task<object> GetAdminsAsync(object query)
    {
        var admins = await _db.AdminAccounts.AsNoTracking().Select(a => new {
            id = a.AdminId,
            email = a.Email,
            firstName = a.FirstName,
            lastName = a.LastName,
            role = a.Role,
            isActive = a.IsActive,
            is2FAEnabled = a.Is2FAEnabled
        }).ToListAsync();
        return new { success = true, data = admins, pagination = new { page = 1, totalCount = admins.Count } };
    }

    public async Task<object> CreateAdminAsync(CreateAdminRequestDto dto)
    {
        var email = AdminAccountHelper.NormalizeEmail(dto.Email);
        var role = AdminAccountHelper.NormalizeAdminRole(dto.Role);
        AdminAccountHelper.ValidatePassword(dto.Password);

        var adminExists = await _db.AdminAccounts.AnyAsync(a => a.Email == email);
        if (adminExists)
        {
            throw new InvalidOperationException("An admin with this email already exists.");
        }

        var admin = new AdminAccount
        {
            Email = email,
            PasswordHash = PasswordHelper.HashPassword(dto.Password),
            FirstName = AdminAccountHelper.RequireValue(dto.FirstName, "First name"),
            LastName = AdminAccountHelper.RequireValue(dto.LastName, "Last name"),
            Role = role,
            IsActive = dto.IsActive,
            Permissions = AdminAccountHelper.ResolvePermissions(role, dto.Permissions),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.AdminAccounts.Add(admin);
        await _db.SaveChangesAsync();
        return new { adminId = admin.AdminId, email = admin.Email, role = admin.Role };
    }
    
    public async Task<object> GetAdminAsync(Guid adminId)
    {
        var a = await _db.AdminAccounts.FindAsync(adminId);
        if (a == null) throw new KeyNotFoundException($"Admin {adminId} not found.");
        return new {
            id = a.AdminId,
            email = a.Email,
            role = a.Role,
            firstName = a.FirstName,
            lastName = a.LastName,
            isActive = a.IsActive,
            permissions = a.Permissions
        };
    }
    
    public async Task UpdateAdminAsync(Guid adminId, UpdateAdminRequestDto dto)
    {
        var a = await _db.AdminAccounts.FindAsync(adminId);
        if (a == null) throw new KeyNotFoundException($"Admin {adminId} not found.");

        var email = AdminAccountHelper.NormalizeEmail(dto.Email);
        var role = AdminAccountHelper.NormalizeAdminRole(dto.Role);

        var emailExists = await _db.AdminAccounts.AnyAsync(existing => existing.AdminId != adminId && existing.Email == email);
        if (emailExists)
        {
            throw new InvalidOperationException("An admin with this email already exists.");
        }

        a.Email = email;
        a.FirstName = AdminAccountHelper.RequireValue(dto.FirstName, "First name");
        a.LastName = AdminAccountHelper.RequireValue(dto.LastName, "Last name");
        a.Role = role;
        a.IsActive = dto.IsActive;
        a.Permissions = AdminAccountHelper.ResolvePermissions(role, dto.Permissions);
        a.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
    }
    
    public async Task DeleteAdminAsync(Guid adminId)
    {
        var a = await _db.AdminAccounts.FindAsync(adminId);
        if (a != null) { _db.AdminAccounts.Remove(a); await _db.SaveChangesAsync(); }
    }
    
    public Task ResetAdminPasswordAsync(Guid adminId) => Task.CompletedTask;
    public Task TerminateAdminSessionsAsync(Guid adminId) => Task.CompletedTask;
}

public class ShopService : IShopService {
    private readonly AppDbContext _db;
    public ShopService(AppDbContext db) => _db = db;

    public async Task<PagedResponse<ShopSummaryDto>> GetShopsAsync(PaginationParams paging)
    {
        var query = _db.Shops
            .Include(s => s.Keeper)
            .Include(s => s.Category)
            .AsNoTracking();

        var totalCount = await query.CountAsync();
        var shops = await query
            .OrderBy(s => s.Name)
            .Skip((paging.PageNumber - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .Select(s => new ShopSummaryDto
            {
                Id = s.ShopId,
                Name = s.Name,
                BusinessName = s.Keeper != null ? s.Keeper.BusinessName : "Unknown",
                Location = s.Address ?? "Unknown",
                Category = s.Category != null ? s.Category.Name : "Unknown",
                Status = s.IsActive ? "Active" : "Inactive",
                IsVerified = s.IsVerified
            })
            .ToListAsync();

        return new PagedResponse<ShopSummaryDto>
        {
            Data = shops,
            Pagination = new PaginationMeta
            {
                Page = paging.PageNumber,
                PageSize = paging.PageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<ShopDetailDto> GetShopAsync(Guid shopId)
    {
        var s = await _db.Shops
            .Include(s => s.Keeper)
            .Include(s => s.Category)
            .FirstOrDefaultAsync(x => x.ShopId == shopId);

        if (s == null) throw new KeyNotFoundException($"Shop {shopId} not found.");

        return new ShopDetailDto
        {
            ShopId = s.ShopId,
            Name = s.Name,
            Description = s.Description,
            Address = s.Address,
            PhoneNumber = s.PhoneNumber,
            Email = s.Email,
            KeeperId = s.KeeperId,
            KeeperName = s.Keeper?.BusinessName ?? "Unknown",
            CategoryId = s.CategoryId,
            CategoryName = s.Category?.Name ?? "None",
            Latitude = s.Latitude,
            Longitude = s.Longitude,
            ImageUrl = s.ImageUrl,
            IsVerified = s.IsVerified,
            IsActive = s.IsActive,
            CreatedAt = s.CreatedAt
        };
    }

    public async Task<ShopDetailDto> CreateShopAsync(CreateShopRequestDto dto)
    {
        var shop = new Shop
        {
            ShopId = Guid.NewGuid(),
            Name = dto.Name,
            Description = dto.Description,
            Address = dto.Address,
            PhoneNumber = dto.PhoneNumber,
            Email = dto.Email,
            KeeperId = dto.KeeperId,
            CategoryId = dto.CategoryId,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            ImageUrl = dto.ImageUrl,
            IsActive = true,
            IsVerified = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Shops.Add(shop);
        await _db.SaveChangesAsync();
        return await GetShopAsync(shop.ShopId);
    }

    public async Task UpdateShopAsync(Guid shopId, UpdateShopRequestDto dto)
    {
        var s = await _db.Shops.FindAsync(shopId);
        if (s == null) throw new KeyNotFoundException($"Shop {shopId} not found.");

        s.Name = dto.Name;
        s.Description = dto.Description;
        s.Address = dto.Address;
        s.PhoneNumber = dto.PhoneNumber;
        s.Email = dto.Email;
        s.CategoryId = dto.CategoryId;
        s.Latitude = dto.Latitude;
        s.Longitude = dto.Longitude;
        s.ImageUrl = dto.ImageUrl;
        s.IsActive = dto.IsActive;
        s.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
    }
    
    public async Task DeleteShopAsync(Guid shopId)
    {
        var s = await _db.Shops.FindAsync(shopId);
        if (s != null) { _db.Shops.Remove(s); await _db.SaveChangesAsync(); }
    }

    public async Task UpdateShopStatusAsync(Guid shopId, UpdateShopStatusDto dto)
    {
        var s = await _db.Shops.FindAsync(shopId);
        if (s != null)
        {
            s.IsActive = dto.Status.Equals("Active", StringComparison.OrdinalIgnoreCase);
            s.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }
    
    public async Task VerifyShopAsync(Guid shopId)
    {
        var s = await _db.Shops.FindAsync(shopId);
        if (s != null) { s.IsVerified = true; await _db.SaveChangesAsync(); }
    }

    public async Task<List<ShopSummaryDto>> GetShopsByKeeperAsync(Guid keeperId)
    {
        return await _db.Shops
            .Include(s => s.Category)
            .Where(s => s.KeeperId == keeperId)
            .Select(s => new ShopSummaryDto
            {
                Id = s.ShopId,
                Name = s.Name,
                BusinessName = string.Empty, // Not needed in this context or usually the same for all
                Location = s.Address ?? "Unknown",
                Category = s.Category != null ? s.Category.Name : "None",
                Status = s.IsActive ? "Active" : "Inactive",
                IsVerified = s.IsVerified
            })
            .ToListAsync();
    }

    public Task AssignTagsAsync(Guid shopId, AssignTagsDto dto) => Task.CompletedTask;
}

public class TagService : ITagService {
    private readonly AppDbContext _db;
    public TagService(AppDbContext db) => _db = db;

    public async Task<List<TagDetailDto>> GetTagsAsync(string? type = null)
    {
        var q = _db.Tags.AsQueryable();
        if (!string.IsNullOrEmpty(type)) q = q.Where(t => t.Type == type);
        
        return await q.Select(t => new TagDetailDto
        {
            TagId = t.TagId,
            Name = t.Name,
            Type = t.Type,
            Color = t.Color,
            IsActive = t.IsActive,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt
        }).ToListAsync();
    }

    public async Task<TagDetailDto> GetTagAsync(Guid tagId)
    {
        var t = await _db.Tags.FindAsync(tagId);
        if (t == null) throw new KeyNotFoundException($"Tag {tagId} not found.");
        
        return new TagDetailDto
        {
            TagId = t.TagId,
            Name = t.Name,
            Type = t.Type,
            Color = t.Color,
            IsActive = t.IsActive,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt
        };
    }

    public async Task<TagDetailDto> CreateTagAsync(CreateTagRequestDto dto)
    {
        var tag = new Tag
        {
            TagId = Guid.NewGuid(),
            Name = dto.Name,
            Type = dto.Type,
            Color = dto.Color,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.Tags.Add(tag);
        await _db.SaveChangesAsync();
        return await GetTagAsync(tag.TagId);
    }

    public async Task UpdateTagAsync(Guid tagId, UpdateTagRequestDto dto)
    {
        var t = await _db.Tags.FindAsync(tagId);
        if (t == null) throw new KeyNotFoundException($"Tag {tagId} not found.");

        t.Name = dto.Name;
        t.Type = dto.Type;
        t.Color = dto.Color;
        t.IsActive = dto.IsActive;
        t.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
    }

    public async Task DeleteTagAsync(Guid tagId)
    {
        var t = await _db.Tags.FindAsync(tagId);
        if (t != null) { _db.Tags.Remove(t); await _db.SaveChangesAsync(); }
    }
}

// Removed NotificationService from here

public class NoOpFirestoreService : IFirestoreService {
    public Task SyncCategoryAsync(Category category, CancellationToken ct = default) => Task.CompletedTask;
    public Task DeleteCategoryAsync(string categoryId, CancellationToken ct = default) => Task.CompletedTask;
    public Task<int> SyncAllCategoriesAsync(IEnumerable<Category> categories, CancellationToken ct = default) => Task.FromResult(0);
    public Task SyncOfferAsync(Offer offer, CancellationToken ct = default) => Task.CompletedTask;
    public Task DeleteOfferAsync(string offerId, CancellationToken ct = default) => Task.CompletedTask;
    public Task SyncJourneyAsync(Journey journey, CancellationToken ct = default) => Task.CompletedTask;
}

public class FirestoreService : IFirestoreService {
    private readonly ILogger<FirestoreService> _logger;
    private readonly FirestoreDb _db;

    public FirestoreService(ILogger<FirestoreService> logger, IConfiguration config) 
    { 
        _logger = logger;
        _db = FirestoreDb.Create(config["Firebase:ProjectId"] ?? "locator-43add");
    }

    public async Task SyncCategoryAsync(Category category, CancellationToken ct = default) 
    {
        var docRef = _db.Collection("categories").Document(category.CategoryId.ToString());
        await docRef.SetAsync(new {
            id = category.CategoryId,
            name = category.Name,
            icon = category.Icon,
            color = category.Color,
            parentId = category.ParentCategoryId,
            updatedAt = Timestamp.FromDateTime(category.UpdatedAt.ToUniversalTime())
        });
    }

    public async Task DeleteCategoryAsync(string categoryId, CancellationToken ct = default) => 
        await _db.Collection("categories").Document(categoryId).DeleteAsync();

    public async Task<int> SyncAllCategoriesAsync(IEnumerable<Category> categories, CancellationToken ct = default) 
    {
        var batch = _db.StartBatch();
        foreach (var cat in categories)
        {
            var docRef = _db.Collection("categories").Document(cat.CategoryId.ToString());
            batch.Set(docRef, new { id = cat.CategoryId, name = cat.Name });
        }
        await batch.CommitAsync();
        return categories.Count();
    }

    public async Task SyncOfferAsync(Offer offer, CancellationToken ct = default)
    {
        var docRef = _db.Collection("offers").Document(offer.OfferId.ToString());
        await docRef.SetAsync(new {
            id = offer.OfferId,
            title = offer.Title,
            shopId = offer.ShopId,
            keeperId = offer.KeeperId,
            status = offer.Status.ToString(),
            startDate = Timestamp.FromDateTime(offer.StartDate.ToUniversalTime()),
            endDate = Timestamp.FromDateTime(offer.EndDate.ToUniversalTime()),
            description = offer.Description,
            updatedAt = Timestamp.FromDateTime(offer.UpdatedAt.ToUniversalTime())
        });
    }

    public async Task DeleteOfferAsync(string offerId, CancellationToken ct = default) =>
        await _db.Collection("offers").Document(offerId).DeleteAsync();

    public async Task SyncJourneyAsync(Journey journey, CancellationToken ct = default)
    {
        var docRef = _db.Collection("journeys").Document(journey.JourneyId.ToString());
        await docRef.SetAsync(new {
            id = journey.JourneyId,
            userId = journey.UserId,
            status = journey.Status,
            startName = journey.StartName,
            endName = journey.EndName,
            updatedAt = Timestamp.FromDateTime(DateTime.UtcNow)
        });
    }
}
