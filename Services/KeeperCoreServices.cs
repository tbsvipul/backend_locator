using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.DTOs.Keepers;
using NaviDeals.AdminAPI.Models.Enums;
using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.Models.Entities;

namespace NaviDeals.AdminAPI.Services;

public class KeeperProfileService : IKeeperProfileService
{
    private readonly AppDbContext _db;
    public KeeperProfileService(AppDbContext db) => _db = db;

    public async Task<KeeperProfileDto> GetProfileAsync(Guid keeperId)
    {
        var keeper = await _db.Keepers.FindAsync(keeperId);
        if (keeper == null) return null!;
        return new KeeperProfileDto { KeeperId = keeper.KeeperId, BusinessName = keeper.BusinessName, Status = keeper.Status };
    }

    public async Task UpdateProfileAsync(Guid keeperId, UpdateKeeperProfileDto dto)
    {
        var keeper = await _db.Keepers.FindAsync(keeperId);
        if (keeper != null)
        {
            keeper.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    public async Task<Guid> RegisterShopAsync(Guid keeperId, RegisterShopDto dto)
    {
        var shopId = Guid.NewGuid();
        _db.Shops.Add(new Shop 
        { 
            ShopId = shopId, 
            KeeperId = keeperId, 
            Name = dto.Name ?? "New Shop",
            Address = dto.Address,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            CategoryId = dto.CategoryId
        });
        await _db.SaveChangesAsync();
        return shopId;
    }

    public async Task<List<object>> GetMyShopsAsync(Guid keeperId)
    {
        var shops = await _db.Shops.Where(s => s.KeeperId == keeperId).ToListAsync();
        return shops.Select(s => (object)s).ToList();
    }

    public async Task SyncWithGoogleBusinessAsync(Guid shopId) 
    {
        var shop = await _db.Shops.FindAsync(shopId);
        if (shop != null)
        {
            shop.IsVerified = true;
            await _db.SaveChangesAsync();
        }
    }
}

public class KeeperOfferService : IKeeperOfferService
{
    private readonly AppDbContext _db;
    private readonly IFirestoreService _firestore;
    public KeeperOfferService(AppDbContext db, IFirestoreService firestore) 
    { 
        _db = db; 
        _firestore = firestore; 
    }

    public async Task<List<KeeperOfferDetailDto>> GetMyOffersAsync(Guid keeperId)
    {
        var offers = await _db.Offers.Where(o => o.KeeperId == keeperId).ToListAsync();
        return offers.Select(o => new KeeperOfferDetailDto 
        { 
            OfferId = o.OfferId, 
            Title = o.Title,
            Status = o.Status,
            RedemptionCount = o.CurrentRedemptions,
            CreatedAt = o.CreatedAt
        }).ToList();
    }

    public async Task<Guid> CreateOfferAsync(Guid keeperId, CreateOfferDto dto)
    {
        var offerId = Guid.NewGuid();
        var offer = new Offer 
        { 
            OfferId = offerId, 
            KeeperId = keeperId, 
            ShopId = dto.ShopId,
            Title = dto.Title,
            Description = dto.Description,
            DiscountPercentage = dto.DiscountPercentage,
            DiscountAmount = dto.DiscountAmount,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            TermsAndConditions = dto.TermsAndConditions,
            Status = OfferStatus.Active
        };
        _db.Offers.Add(offer);
        await _db.SaveChangesAsync();
        await _firestore.SyncOfferAsync(offer);
        return offerId;
    }

    public async Task<KeeperOfferDetailDto> GetOfferDetailAsync(Guid keeperId, Guid offerId)
    {
        var o = await _db.Offers.FindAsync(offerId);
        if (o == null) return null!;
        if (o.KeeperId != keeperId) throw new UnauthorizedAccessException("Offer straight up doesn't belong to you.");
        return new KeeperOfferDetailDto 
        { 
            OfferId = o.OfferId, 
            Title = o.Title,
            Status = o.Status,
            RedemptionCount = o.CurrentRedemptions,
            CreatedAt = o.CreatedAt
        };
    }

    public async Task UpdateOfferAsync(Guid keeperId, Guid offerId, CreateOfferDto dto)
    {
        var offer = await _db.Offers.FindAsync(offerId);
        if (offer != null)
        {
            if (offer.KeeperId != keeperId) throw new UnauthorizedAccessException("Cannot update other keeper's offer.");
            offer.Title = dto.Title;
            offer.Description = dto.Description;
            offer.DiscountPercentage = dto.DiscountPercentage;
            offer.DiscountAmount = dto.DiscountAmount;
            offer.StartDate = dto.StartDate;
            offer.EndDate = dto.EndDate;
            offer.TermsAndConditions = dto.TermsAndConditions;
            offer.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            await _firestore.SyncOfferAsync(offer);
        }
    }

    public async Task DeleteOfferAsync(Guid keeperId, Guid offerId)
    {
        var offer = await _db.Offers.FindAsync(offerId);
        if (offer != null)
        {
            if (offer.KeeperId != keeperId) throw new UnauthorizedAccessException("Cannot delete other keeper's offer.");
            _db.Offers.Remove(offer);
            await _db.SaveChangesAsync();
            await _firestore.DeleteOfferAsync(offerId.ToString());
        }
    }

    public async Task BulkUploadOffersAsync(Guid keeperId, Stream csvStream)
    {
        using var reader = new StreamReader(csvStream);
        var csv = await reader.ReadToEndAsync();
        var lines = csv.Split('\n').Skip(1); // Skip header

        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = line.Split(',');
            if (parts.Length < 7) continue;

            try
            {
                var offer = new Offer
                {
                    OfferId = Guid.NewGuid(),
                    KeeperId = keeperId,
                    ShopId = Guid.Parse(parts[6].Trim()),
                    Title = parts[0].Trim(),
                    Description = parts[1].Trim(),
                    DiscountPercentage = decimal.TryParse(parts[2].Trim(), out var dp) ? dp : null,
                    DiscountAmount = decimal.TryParse(parts[3].Trim(), out var da) ? da : null,
                    StartDate = DateTime.TryParse(parts[4].Trim(), out var sd) ? sd : DateTime.UtcNow,
                    EndDate = DateTime.TryParse(parts[5].Trim(), out var ed) ? ed : DateTime.UtcNow.AddMonths(1),
                    Status = OfferStatus.Active
                };
                _db.Offers.Add(offer);
                await _firestore.SyncOfferAsync(offer);
            }
            catch { /* skip invalid lines */ }
        }
        await _db.SaveChangesAsync();
    }
}

public class KeeperDashboardService : IKeeperDashboardService
{
    private readonly AppDbContext _db;
    public KeeperDashboardService(AppDbContext db) => _db = db;

    public async Task<KeeperDashboardDto> GetDashboardAsync(Guid keeperId)
    {
        var activeOffersCount = await _db.Offers.CountAsync(o => o.KeeperId == keeperId && o.Status == OfferStatus.Active);
        var totalRedemptions = await _db.Redemptions.CountAsync(r => _db.Offers.Any(o => o.OfferId == r.OfferId && o.KeeperId == keeperId));
        
        return new KeeperDashboardDto 
        { 
            ActiveOffersCount = activeOffersCount,
            TotalRedemptions = totalRedemptions
        };
    }

    public async Task<KeeperTrafficDto> GetTrafficAnalyticsAsync(Guid shopId)
    {
        // Mocking viewers near shop for now using redemptions as a proxy or just zero
        return await Task.FromResult(new KeeperTrafficDto { CurrentViewersNearShop = 0 });
    }
}
