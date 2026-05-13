using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Users;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Services.Interfaces;

namespace NaviDeals.AdminAPI.Services;

public class UserProfileService : IUserProfileService
{
    private readonly AppDbContext _db;
    public UserProfileService(AppDbContext db) => _db = db;

    public async Task<UserProfileDto> GetProfileAsync(Guid userId)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null) return null!;
        return new UserProfileDto 
        { 
            UserId = user.UserId, 
            FirstName = user.FirstName, 
            LastName = user.LastName, 
            Email = user.Email ?? "",
            ProfilePhotoUrl = user.ProfilePhotoUrl
        };
    }

    public async Task UpdateProfileAsync(Guid userId, UpdateUserProfileDto dto)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user != null)
        {
            user.FirstName = dto.FirstName ?? user.FirstName;
            user.LastName = dto.LastName ?? user.LastName;
            user.PhoneNumber = dto.PhoneNumber ?? user.PhoneNumber;
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    public async Task<string> UploadPhotoAsync(Guid userId, Stream photoStream, string fileName)
    {
        var photoUrl = $"/uploads/profiles/{userId}_{fileName}";
        var user = await _db.Users.FindAsync(userId);
        if (user != null)
        {
            user.ProfilePhotoUrl = photoUrl;
            await _db.SaveChangesAsync();
        }
        return photoUrl;
    }

    public async Task UpdateFcmTokenAsync(Guid userId, string token)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user != null)
        {
            user.FcmToken = token;
            await _db.SaveChangesAsync();
        }
    }

    public async Task<UserHomeDto> GetHomeDataAsync(double? lat, double? lng)
    {
        var trending = await _db.Offers
            .Include(o => o.Shop)
            .ThenInclude(s => s.Category)
            .Include(o => o.Category)
            .Where(o => o.IsActive)
            .OrderByDescending(o => o.CreatedAt)
            .Take(5)
            .Select(o => new OfferSummaryDto
            {
                OfferId = o.OfferId,
                Title = o.Title,
                Description = o.Description,
                ShopName = o.Shop.Name,
                Category = o.Category != null
                    ? o.Category.Name
                    : o.Shop.Category != null
                        ? o.Shop.Category.Name
                        : "General",
                Address = o.Shop.Address,
                Latitude = o.Shop.Latitude,
                Longitude = o.Shop.Longitude,
                ImageUrl = o.ImageUrl ?? o.Shop.ImageUrl,
                DiscountPercentage = o.DiscountPercentage,
                EndDate = o.EndDate,
            })
            .ToListAsync();

        var nearby = await _db.Shops
            .Include(s => s.Category)
            .Where(s => s.IsActive)
            .Take(5)
            .ToListAsync();

        var categories = await _db.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .Take(8)
            .Select(c => new CategorySummaryDto
            {
                CategoryId = c.CategoryId,
                Name = c.Name,
                Icon = c.Icon,
            })
            .ToListAsync();

        return new UserHomeDto 
        { 
            RecommendedOffers = trending,
            NearbyShops = nearby.Select(s => new NearbyShopDto { 
                ShopId = s.ShopId, 
                Name = s.Name, 
                Address = s.Address, 
                Latitude = s.Latitude, 
                Longitude = s.Longitude,
                ImageUrl = s.ImageUrl,
            }).ToList(),
            Categories = categories,
        };
    }
}

public class RouteService : IRouteService
{
    private readonly AppDbContext _db;
    public RouteService(AppDbContext db) => _db = db;

    public async Task<RouteResponseDto> CalculateRouteAsync(Guid userId, RouteCalculateRequestDto dto)
    {
        var route = new RouteRecord
        {
            UserId = userId,
            StartLatitude = dto.OriginLat,
            StartLongitude = dto.OriginLng,
            EndLatitude = dto.DestinationLat,
            EndLongitude = dto.DestinationLng,
            Status = Models.Enums.RouteStatus.Active
        };
        _db.Routes.Add(route);
        await _db.SaveChangesAsync();
        return new RouteResponseDto { RouteId = route.RouteId };
    }

    public async Task<List<OfferSummaryDto>> GetOffersAlongRouteAsync(Guid routeId)
    {
        return await _db.Offers
            .Include(o => o.Shop)
            .ThenInclude(s => s.Category)
            .Include(o => o.Category)
            .Where(o => o.IsActive)
            .Take(100)
            .Select(o => new OfferSummaryDto
            {
                OfferId = o.OfferId,
                ShopId = o.ShopId,
                Title = o.Title,
                Description = o.Description,
                ShopName = o.Shop.Name,
                Category = o.Category != null
                    ? o.Category.Name
                    : o.Shop.Category != null
                        ? o.Shop.Category.Name
                        : "General",
                Address = o.Shop.Address,
                Latitude = o.Shop.Latitude,
                Longitude = o.Shop.Longitude,
                ImageUrl = o.ImageUrl ?? o.Shop.ImageUrl,
                DiscountPercentage = o.DiscountPercentage,
                EndDate = o.EndDate,
            })
            .ToListAsync();
    }

    public async Task<RouteResponseDto> OptimizeRouteAsync(Guid routeId)
    {
        var route = await _db.Routes.FindAsync(routeId);
        return new RouteResponseDto { RouteId = route?.RouteId ?? routeId };
    }

    public async Task<RouteResponseDto?> GetActiveRouteAsync(Guid userId)
    {
        var route = await _db.Routes.OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(r => r.UserId == userId && r.Status == Models.Enums.RouteStatus.Active);
        
        if (route == null) return null;
        return new RouteResponseDto { RouteId = route.RouteId };
    }

    public async Task<List<RouteResponseDto>> GetRouteHistoryAsync(Guid userId)
    {
        return await _db.Routes.Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new RouteResponseDto { RouteId = r.RouteId })
            .ToListAsync();
    }
}

public class UserOfferService : IOfferService
{
    private readonly AppDbContext _db;
    public UserOfferService(AppDbContext db) => _db = db;

    public async Task<List<OfferSummaryDto>> GetNearbyOffersAsync(double lat, double lng)
    {
        return await _db.Offers
            .Include(o => o.Shop)
            .ThenInclude(s => s.Category)
            .Include(o => o.Category)
            .Where(o => o.IsActive && 
                   o.Shop.Latitude >= lat - 0.2 && o.Shop.Latitude <= lat + 0.2 &&
                   o.Shop.Longitude >= lng - 0.2 && o.Shop.Longitude <= lng + 0.2)
            .OrderBy(o => (o.Shop.Latitude - lat) * (o.Shop.Latitude - lat) + (o.Shop.Longitude - lng) * (o.Shop.Longitude - lng))
            .Take(50)
            .Select(o => new OfferSummaryDto
            {
                OfferId = o.OfferId,
                ShopId = o.ShopId,
                Title = o.Title,
                Description = o.Description,
                ShopName = o.Shop.Name,
                Category = o.Category != null
                    ? o.Category.Name
                    : o.Shop.Category != null
                        ? o.Shop.Category.Name
                        : "General",
                Address = o.Shop.Address,
                Latitude = o.Shop.Latitude,
                Longitude = o.Shop.Longitude,
                ImageUrl = o.ImageUrl ?? o.Shop.ImageUrl,
                DiscountPercentage = o.DiscountPercentage,
                EndDate = o.EndDate,
            })
            .ToListAsync();
    }

    public async Task<OfferDetailDto> GetOfferDetailAsync(Guid offerId, Guid userId)
    {
        var offer = await _db.Offers
            .Include(o => o.Shop)
            .ThenInclude(s => s.Category)
            .Include(o => o.Category)
            .FirstOrDefaultAsync(o => o.OfferId == offerId);
        if (offer == null) return null!;
        return new OfferDetailDto
        {
            OfferId = offer.OfferId,
            Title = offer.Title,
            Description = offer.Description,
            ShopName = offer.Shop?.Name,
            Category = offer.Category?.Name ?? offer.Shop?.Category?.Name,
            ShopAddress = offer.Shop?.Address,
            Latitude = offer.Shop?.Latitude,
            Longitude = offer.Shop?.Longitude,
            ImageUrl = offer.ImageUrl ?? offer.Shop?.ImageUrl,
            TermsAndConditions = offer.TermsAndConditions,
            DiscountPercentage = offer.DiscountPercentage,
            EndDate = offer.EndDate,
        };
    }

    public async Task<Guid> RedeemOfferAsync(Guid offerId, Guid userId)
    {
        var offer = await _db.Offers.FindAsync(offerId);
        var redemption = new Redemption 
        { 
            UserId = userId, 
            OfferId = offerId, 
            ShopId = offer?.ShopId ?? Guid.Empty,
            RedeemedAt = DateTime.UtcNow,
            Status = Models.Enums.RedemptionStatus.Redeemed
        };
        _db.Redemptions.Add(redemption);
        await _db.SaveChangesAsync();
        return redemption.RedemptionId;
    }

    public async Task SaveOfferAsync(Guid offerId, Guid userId)
    {
        var fav = new Favourite { UserId = userId, OfferId = offerId, Type = "offer" };
        _db.Favourites.Add(fav);
        await _db.SaveChangesAsync();
    }

    public async Task RateOfferAsync(Guid offerId, Guid userId, int rating, string? comment)
    {
        var review = new Review { UserId = userId, OfferId = offerId, Rating = rating, Comment = comment };
        _db.Reviews.Add(review);
        await _db.SaveChangesAsync();
    }
}

public class UserHistoryService : IUserHistoryService
{
    private readonly AppDbContext _db;
    public UserHistoryService(AppDbContext db) => _db = db;

    public async Task<List<RedemptionHistoryDto>> GetRedemptionHistoryAsync(Guid userId)
    {
        return await _db.Redemptions.Include(r => r.Offer)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.RedeemedAt)
            .Select(r => new RedemptionHistoryDto { RedemptionId = r.RedemptionId, OfferTitle = r.Offer != null ? r.Offer.Title : "Unknown Offer" })
            .ToListAsync();
    }

    public async Task<LoyaltySummaryDto> GetLoyaltyWalletAsync(Guid userId)
    {
        var wallet = await _db.LoyaltyWallets.FirstOrDefaultAsync(w => w.UserId == userId);
        return new LoyaltySummaryDto { CurrentPoints = wallet?.CurrentPoints ?? 0, Tier = wallet?.Tier ?? "Silver" };
    }

    public async Task<object> GetSavingsSummaryAsync(Guid userId)
    {
        var totalSaved = await _db.Redemptions.Include(r => r.Offer)
            .Where(r => r.UserId == userId && r.Offer != null)
            .SumAsync(r => r.Offer!.DiscountAmount ?? 0);
        return new { totalSaved };
    }
}

public class FavouriteService : IFavouriteService
{
    private readonly AppDbContext _db;
    public FavouriteService(AppDbContext db) => _db = db;

    public async Task<List<object>> GetFavouritesAsync(Guid userId)
    {
        return await _db.Favourites.Where(f => f.UserId == userId).ToListAsync<object>();
    }

    public async Task ToggleFavouriteAsync(Guid userId, ToggleFavouriteDto dto)
    {
        var fav = await _db.Favourites.FirstOrDefaultAsync(f => f.UserId == userId && (f.ShopId == dto.ShopId || f.OfferId == dto.OfferId));
        if (fav != null) _db.Favourites.Remove(fav);
        else _db.Favourites.Add(new Favourite { UserId = userId, ShopId = dto.ShopId, OfferId = dto.OfferId, Type = dto.ShopId.HasValue ? "shop" : "offer" });
        await _db.SaveChangesAsync();
    }
}
