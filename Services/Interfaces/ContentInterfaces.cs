using NaviDeals.AdminAPI.DTOs.Categories;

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
    Task ApproveAsync(Guid itemId, object dto);
    Task RejectAsync(Guid itemId, object dto);
    Task EditContentAsync(Guid itemId, object dto);
    Task EscalateAsync(Guid itemId, object dto);
    Task HideAsync(Guid itemId);
    Task<object> GetReportsAsync(object query);
    Task DismissReportAsync(Guid reportId, object dto);
    Task TakeActionOnReportAsync(Guid reportId, object dto);
    Task<object> GetStatsAsync();
}

public interface IAnalyticsService {
    Task<object> GetUserAnalyticsAsync(object query);
    Task<object> GetJourneyAnalyticsAsync(object query);
    Task<object> GetRevenueAnalyticsAsync(object query);
    Task<object> GetRealTimeMetricsAsync();
    Task<object> GetPrebuiltReportAsync(string reportType, object query, string format);
    Task<object> GenerateCustomReportAsync(object dto);
    Task<object> GetFullDashboardAsync();
}
