using NaviDeals.AdminAPI.DTOs.Categories;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Moderation;
using NaviDeals.AdminAPI.DTOs.Analytics;

namespace NaviDeals.AdminAPI.Services.Interfaces;

public interface ICategoryService {
    Task<List<CategoryTreeDto>> GetCategoryTreeAsync(bool includeInactive = false, CancellationToken ct = default);
    Task<CategoryTreeDto> CreateCategoryAsync(CreateCategoryRequestDto dto, CancellationToken ct = default);
    Task<CategoryTreeDto> UpdateCategoryAsync(Guid categoryId, UpdateCategoryRequestDto dto, CancellationToken ct = default);
    Task DeleteCategoryAsync(Guid categoryId, Guid? reassignToId = null, CancellationToken ct = default);
    Task ReorderCategoriesAsync(ReorderCategoriesRequestDto dto, CancellationToken ct = default);
    Task<object> GetCategoryAnalyticsAsync(Guid categoryId, CancellationToken ct = default);
    Task<int> SyncAllToFirestoreAsync(CancellationToken ct = default);
}

public interface IModerationService {
    Task<PagedResponse<ModerationQueueItemDto>> GetQueueAsync(ModerationQueueQueryDto query, CancellationToken ct = default);
    Task<ModerationQueueItemDto> GetItemDetailAsync(Guid itemId, CancellationToken ct = default);
    Task ApproveAsync(Guid itemId, ApproveDto dto, CancellationToken ct = default);
    Task RejectAsync(Guid itemId, RejectDto dto, CancellationToken ct = default);
    Task EditContentAsync(Guid itemId, EditDto dto, CancellationToken ct = default);
    Task EscalateAsync(Guid itemId, EscalateDto dto, CancellationToken ct = default);
    Task HideAsync(Guid itemId, CancellationToken ct = default);
    Task<object> GetReportsAsync(object query, CancellationToken ct = default);
    Task DismissReportAsync(Guid reportId, DismissReportDto dto, CancellationToken ct = default);
    Task TakeActionOnReportAsync(Guid reportId, ActionOnReportDto dto, CancellationToken ct = default);
    Task<object> GetStatsAsync(CancellationToken ct = default);
}

public interface IAnalyticsService {
    Task<object> GetUserAnalyticsAsync(object? query, CancellationToken ct = default);
    Task<object> GetJourneyAnalyticsAsync(object? query, CancellationToken ct = default);
    Task<object> GetRevenueAnalyticsAsync(object? query, CancellationToken ct = default);
    Task<object> GetRealTimeMetricsAsync(CancellationToken ct = default);
    Task<object> GetPrebuiltReportAsync(string reportType, object? query, string format, CancellationToken ct = default);
    Task<object> GenerateCustomReportAsync(GenerateCustomReportDto dto, CancellationToken ct = default);
    Task<object> GetFullDashboardAsync(CancellationToken ct = default);
}
