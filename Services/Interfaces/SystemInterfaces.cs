using System.Security.Claims;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Shops;
using NaviDeals.AdminAPI.DTOs.Tags;
using NaviDeals.AdminAPI.DTOs.System;
using NaviDeals.AdminAPI.DTOs.Settings;

namespace NaviDeals.AdminAPI.Services.Interfaces;

public interface ISystemService {
    Task<object> GetHealthAsync();
    Task<PagedResponse<ErrorLog>> GetErrorLogsAsync(PaginationParams paging);
    Task ResolveErrorAsync(Guid logId, ResolveErrorDto dto);
    Task<object> GetApiPerformanceAsync(object query);
    Task<object> GetAlertsAsync();
    Task<PagedResponse<AuditLog>> GetAuditLogsAsync(PaginationParams paging);
    Task ToggleMaintenanceModeAsync(ToggleMaintenanceModeDto dto);
    Task<NaviDeals.AdminAPI.DTOs.System.SystemConfigDto> GetConfigAsync();
}

public interface ISettingsService {
    Task<object> GetSettingsAsync();
    Task UpdateSettingsAsync(UpdateSettingsDto dto);
    Task<object> GetSecuritySettingsAsync();
    Task UpdateSecuritySettingsAsync(UpdateSecurityDto dto);
    Task<object> GetAdminsAsync(object query);
    Task<object> CreateAdminAsync(CreateAdminRequestDto dto);
    Task<object> GetAdminAsync(Guid adminId);
    Task UpdateAdminAsync(Guid adminId, UpdateAdminRequestDto dto);
    Task DeleteAdminAsync(Guid adminId);
    Task ResetAdminPasswordAsync(Guid adminId);
    Task TerminateAdminSessionsAsync(Guid adminId);
}

public interface IFirestoreService {
    Task SyncCategoryAsync(Category category, CancellationToken ct = default);
    Task DeleteCategoryAsync(string categoryId, CancellationToken ct = default);
    Task<int> SyncAllCategoriesAsync(IEnumerable<Category> categories, CancellationToken ct = default);
    
    Task SyncOfferAsync(Offer offer, CancellationToken ct = default);
    Task DeleteOfferAsync(string offerId, CancellationToken ct = default);
    
    Task SyncJourneyAsync(Journey journey, CancellationToken ct = default);
}

public interface IShopService {
    Task<PagedResponse<ShopSummaryDto>> GetShopsAsync(PaginationParams paging);
    Task<ShopDetailDto> GetShopAsync(Guid shopId);
    Task<ShopDetailDto> CreateShopAsync(CreateShopRequestDto dto);
    Task UpdateShopAsync(Guid shopId, UpdateShopRequestDto dto);
    Task DeleteShopAsync(Guid shopId);
    Task UpdateShopStatusAsync(Guid shopId, UpdateShopStatusDto dto);
    Task VerifyShopAsync(Guid shopId);
    Task<List<ShopSummaryDto>> GetShopsByKeeperAsync(Guid keeperId);
    Task AssignTagsAsync(Guid shopId, AssignTagsDto dto);
}

public interface ITagService {
    Task<List<TagDetailDto>> GetTagsAsync(string? type = null);
    Task<TagDetailDto> GetTagAsync(Guid tagId);
    Task<TagDetailDto> CreateTagAsync(CreateTagRequestDto dto);
    Task UpdateTagAsync(Guid tagId, UpdateTagRequestDto dto);
    Task DeleteTagAsync(Guid tagId);
}

public interface INotificationService {
    Task<PagedResponse<NotificationSummaryDto>> GetNotificationsAsync(PaginationParams paging, string? status = null);
    Task<NotificationDetailDto> GetNotificationByIdAsync(Guid notificationId);
    Task<NotificationDetailDto> CreateNotificationAsync(CreateNotificationDto dto, Guid adminId);
    Task UpdateNotificationAsync(Guid notificationId, UpdateNotificationDto dto);
    Task DeleteNotificationAsync(Guid notificationId);
    Task SendNotificationAsync(Guid notificationId);
    Task<NotificationStatsDto> GetNotificationStatsAsync();
}
