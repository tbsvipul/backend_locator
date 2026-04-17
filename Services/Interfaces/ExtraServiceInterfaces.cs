using NaviDeals.AdminAPI.DTOs.Public;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Keepers;
using NaviDeals.AdminAPI.DTOs.Users;
using NaviDeals.AdminAPI.DTOs.Common;

namespace NaviDeals.AdminAPI.Services.Interfaces;

public interface IReviewService
{
    Task<PagedResponse<ReviewDto>> GetReviewsAsync(Guid? shopId, Guid? offerId, PaginationParams paging);
    Task ReplyToReviewAsync(Guid reviewId, ReviewReplyDto dto);
    Task SubmitReviewAsync(Guid userId, SubmitReviewDto dto);
}

public interface ILoyaltyService
{
    Task<object> GetLoyaltyProgramAsync(Guid shopId);
    Task ManageLoyaltyProgramAsync(Guid shopId, object dto);
}

public interface IAdminPanelService
{
    Task<AdminDashboardSummaryDto> GetDashboardSummaryAsync();
    Task<PagedResponse<JourneyHistoryDto>> GetJourneysAsync(PaginationParams paging);
    Task SendPushNotificationAsync(PushNotificationRequestDto dto);
}

public interface IRuleService
{
    Task<List<object>> GetRulesAsync();
    Task AddRuleAsync(CreateRuleDto dto);
}

public interface IPlacesService
{
    Task<List<PlaceSearchResponseDto>> SearchPlacesAsync(string query);
    Task<List<TrendingOfferDto>> GetTrendingOffersAsync();
}
