using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.DTOs.Public;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Keepers;
using NaviDeals.AdminAPI.DTOs.Users;
using NaviDeals.AdminAPI.DTOs.Common;
using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Models.Enums;

namespace NaviDeals.AdminAPI.Services;

public class ExtraServiceStub : IReviewService, ILoyaltyService, IAdminPanelService, IRuleService, IPlacesService
{
    private readonly AppDbContext _db;
    public ExtraServiceStub(AppDbContext db) => _db = db;

    public async Task<PagedResponse<ReviewDto>> GetReviewsAsync(Guid? shopId, Guid? offerId, PaginationParams paging)
    {
        var query = _db.Reviews
            .Include(r => r.User)
            .Include(r => r.Shop)
            .Include(r => r.Offer)
            .AsNoTracking();

        if (shopId.HasValue) query = query.Where(r => r.ShopId == shopId.Value);
        if (offerId.HasValue) query = query.Where(r => r.OfferId == offerId.Value);

        var totalCount = await query.CountAsync();
        var reviews = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((paging.PageNumber - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .Select(r => new ReviewDto
            {
                ReviewId = r.ReviewId,
                UserId = r.UserId,
                UserFullName = r.User != null ? $"{r.User.FirstName} {r.User.LastName}" : "Unknown",
                ShopId = r.ShopId,
                ShopName = r.Shop != null ? r.Shop.Name : "Unknown",
                OfferId = r.OfferId,
                OfferTitle = r.Offer != null ? r.Offer.Title : null,
                Rating = r.Rating,
                Comment = r.Comment,
                Reply = r.Reply,
                RepliedAt = r.RepliedAt,
                CreatedAt = r.CreatedAt,
                Status = r.Status.ToString()
            })
            .ToListAsync();

        return new PagedResponse<ReviewDto>
        {
            Data = reviews,
            Pagination = new PaginationMeta { Page = paging.PageNumber, PageSize = paging.PageSize, TotalCount = totalCount }
        };
    }
    public async Task ReplyToReviewAsync(Guid reviewId, ReviewReplyDto dto)
    {
        var review = await _db.Reviews.FindAsync(reviewId);
        if (review != null)
        {
            review.Reply = dto.Reply;
            review.RepliedAt = DateTime.UtcNow;
            review.Status = ReviewStatus.Published;
            await _db.SaveChangesAsync();
        }
    }

    public async Task SubmitReviewAsync(Guid userId, SubmitReviewDto dto)
    {
        var review = new Review
        {
            UserId = userId,
            ShopId = dto.ShopId,
            OfferId = dto.OfferId,
            Rating = dto.Rating,
            Comment = dto.Comment,
            Status = ReviewStatus.Pending
        };
        _db.Reviews.Add(review);
        await _db.SaveChangesAsync();
    }

    public async Task<object> GetLoyaltyProgramAsync(Guid shopId) 
    {
        return await Task.FromResult<object>(new { IsEnabled = false, PointsPerOrder = 0 });
    }
    public Task ManageLoyaltyProgramAsync(Guid shopId, object dto) => Task.CompletedTask;

    public async Task<AdminDashboardSummaryDto> GetDashboardSummaryAsync()
    {
        return new AdminDashboardSummaryDto 
        { 
            TotalUsers = await _db.Users.CountAsync(),
            PendingKeepers = await _db.Keepers.CountAsync(k => k.Status == KeeperStatus.PendingApproval),
            PendingShops = await _db.Shops.CountAsync(s => !s.IsVerified),
            PendingOffers = await _db.Offers.CountAsync(o => o.Status == OfferStatus.Pending),
            TotalPlatformSavings = await _db.Redemptions.SumAsync(r => r.SavedAmount ?? 0)
        };
    }
    public async Task<PagedResponse<JourneyHistoryDto>> GetJourneysAsync(PaginationParams paging)
    {
        var query = _db.Journeys.Include(j => j.User).AsNoTracking();
        var totalCount = await query.CountAsync();
        var journeys = await query
            .OrderByDescending(j => j.StartTime)
            .Skip((paging.PageNumber - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .Select(j => new JourneyHistoryDto
            {
                JourneyId = j.JourneyId,
                UserId = j.UserId,
                UserEmail = j.User != null ? j.User.Email ?? "" : "",
                Type = j.Type,
                StartName = j.StartName,
                StartLat = j.StartLat,
                StartLng = j.StartLng,
                EndName = j.EndName,
                EndLat = j.EndLat,
                EndLng = j.EndLng,
                StartTime = j.StartTime,
                EndTime = j.EndTime,
                Distance = j.Distance,
                Duration = j.Duration,
                Tags = new List<string>(),
                ShopsEncountered = new List<string>()
            })
            .ToListAsync();

        return new PagedResponse<JourneyHistoryDto>
        {
            Data = journeys,
            Pagination = new PaginationMeta { Page = paging.PageNumber, PageSize = paging.PageSize, TotalCount = totalCount }
        };
    }
    public Task SendPushNotificationAsync(PushNotificationRequestDto dto) => Task.CompletedTask;

    public async Task<List<object>> GetRulesAsync() => await _db.PlatformRules.Select(r => (object)r).ToListAsync();
    public async Task AddRuleAsync(CreateRuleDto dto)
    {
        _db.PlatformRules.Add(new PlatformRule 
        { 
            Key = dto.Key, 
            Value = dto.Value, 
            Group = dto.Group ?? "General",
            Description = dto.Description 
        });
        await _db.SaveChangesAsync();
    }

    public async Task<List<PlaceSearchResponseDto>> SearchPlacesAsync(string query)
    {
        var normalizedQuery = query.ToLower().Trim();
        return await _db.Shops
            .AsNoTracking()
            .Where(s => s.Name.ToLower().Contains(normalizedQuery) || (s.Address != null && s.Address.ToLower().Contains(normalizedQuery)))
            .Select(s => new PlaceSearchResponseDto 
            { 
                Name = s.Name, 
                Address = s.Address ?? "", 
                Latitude = s.Latitude ?? 0, 
                Longitude = s.Longitude ?? 0 
            })
            .ToListAsync();
    }

    public async Task<List<TrendingOfferDto>> GetTrendingOffersAsync()
    {
        return await _db.Offers
            .Include(o => o.Shop)
            .AsNoTracking()
            .OrderByDescending(o => o.CurrentRedemptions)
            .Select(o => new TrendingOfferDto 
            { 
                OfferId = o.OfferId, 
                Title = o.Title, 
                ShopName = o.Shop != null ? o.Shop.Name : "Unknown",
                PopularityScore = o.CurrentRedemptions
            })
            .Take(10)
            .ToListAsync();
    }
}
