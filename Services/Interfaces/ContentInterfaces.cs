using NaviDeals.AdminAPI.DTOs.Categories;
using NaviDeals.AdminAPI.DTOs.Moderation;
using NaviDeals.AdminAPI.DTOs.Analytics;

namespace NaviDeals.AdminAPI.Services.Interfaces;

public interface ICategoryService {
    Task<List<CategoryTreeDto>> GetCategoryTreeAsync(bool includeInactive = false);
    Task<CategoryTreeDto> CreateCategoryAsync(CreateCategoryRequestDto dto);
    Task<CategoryTreeDto> UpdateCategoryAsync(Guid categoryId, UpdateCategoryRequestDto dto);
    Task DeleteCategoryAsync(Guid categoryId, Guid? reassignToId = null);
    Task ReorderCategoriesAsync(ReorderCategoriesRequestDto dto);
    Task<object> GetCategoryAnalyticsAsync(Guid categoryId);
    Task<int> SyncAllToFirestoreAsync();
}

public interface IModerationService {
    Task<object> GetQueueAsync(object query);
    Task<object> GetItemDetailAsync(Guid itemId);
    Task ApproveAsync(Guid itemId, ApproveDto dto);
    Task RejectAsync(Guid itemId, RejectDto dto);
    Task EditContentAsync(Guid itemId, EditDto dto);
    Task EscalateAsync(Guid itemId, EscalateDto dto);
    Task HideAsync(Guid itemId);
    Task<object> GetReportsAsync(object query);
    Task DismissReportAsync(Guid reportId, DismissReportDto dto);
    Task TakeActionOnReportAsync(Guid reportId, ActionOnReportDto dto);
    Task<object> GetStatsAsync();
}

public interface IAnalyticsService {
    Task<object> GetUserAnalyticsAsync(object query);
    Task<object> GetJourneyAnalyticsAsync(object query);
    Task<object> GetRevenueAnalyticsAsync(object query);
    Task<object> GetRealTimeMetricsAsync();
    Task<object> GetPrebuiltReportAsync(string reportType, object query, string format);
    Task<object> GenerateCustomReportAsync(GenerateCustomReportDto dto);
    Task<object> GetFullDashboardAsync();
}
