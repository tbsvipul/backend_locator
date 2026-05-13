using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using NaviDeals.AdminAPI.Data.Interfaces;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Shops;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Services.Interfaces;

namespace NaviDeals.AdminAPI.Services;

public class ShopService : IShopService
{
    private readonly IRepository<Shop> _shopRepo;
    private readonly IRepository<Tag> _tagRepo;
    private readonly ILogger<ShopService> _logger;

    public ShopService(IRepository<Shop> shopRepo, IRepository<Tag> tagRepo, ILogger<ShopService> logger)
    {
        _shopRepo = shopRepo;
        _tagRepo = tagRepo;
        _logger = logger;
    }

    public async Task<PagedResponse<ShopSummaryDto>> GetShopsAsync(ShopListQueryDto query, CancellationToken ct = default)
    {
        var shopsQuery = _shopRepo.Query()
            .Include(s => s.Keeper)
            .Include(s => s.Category)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            shopsQuery = shopsQuery.Where(s =>
                s.Name.ToLower().Contains(search) ||
                ((s.Address ?? string.Empty).ToLower().Contains(search)) ||
                (s.Keeper != null && s.Keeper.BusinessName.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var normalizedStatus = query.Status.Trim().ToLower();
            shopsQuery = normalizedStatus switch
            {
                "active" => shopsQuery.Where(s => s.IsActive),
                "inactive" => shopsQuery.Where(s => !s.IsActive),
                "verified" => shopsQuery.Where(s => s.IsVerified),
                "unverified" => shopsQuery.Where(s => !s.IsVerified),
                _ => shopsQuery
            };
        }

        if (query.KeeperId.HasValue)
        {
            shopsQuery = shopsQuery.Where(s => s.KeeperId == query.KeeperId.Value);
        }

        var totalCount = await shopsQuery.CountAsync(ct);
        var shops = await shopsQuery
            .OrderBy(s => s.Name)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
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
            .ToListAsync(ct);

        return new PagedResponse<ShopSummaryDto>
        {
            Data = shops,
            Pagination = new PaginationMeta
            {
                Page = query.PageNumber,
                PageSize = query.PageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<ShopDetailDto> GetShopAsync(Guid shopId, CancellationToken ct = default)
    {
        var s = await _shopRepo.Query()
            .Include(s => s.Keeper)
            .Include(s => s.Category)
            .FirstOrDefaultAsync(x => x.ShopId == shopId, ct);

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

    public async Task<ShopDetailDto> CreateShopAsync(CreateShopRequestDto dto, CancellationToken ct = default)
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
        await _shopRepo.AddAsync(shop, ct);
        await _shopRepo.SaveChangesAsync(ct);
        return await GetShopAsync(shop.ShopId, ct);
    }

    public async Task UpdateShopAsync(Guid shopId, UpdateShopRequestDto dto, CancellationToken ct = default)
    {
        var s = await _shopRepo.GetByIdAsync(shopId, ct);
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

        _shopRepo.Update(s);
        await _shopRepo.SaveChangesAsync(ct);
    }

    public async Task DeleteShopAsync(Guid shopId, CancellationToken ct = default)
    {
        var s = await _shopRepo.GetByIdAsync(shopId, ct);
        if (s != null)
        {
            _shopRepo.Remove(s);
            await _shopRepo.SaveChangesAsync(ct);
        }
    }

    public async Task UpdateShopStatusAsync(Guid shopId, UpdateShopStatusDto dto, CancellationToken ct = default)
    {
        var s = await _shopRepo.GetByIdAsync(shopId, ct);
        if (s != null)
        {
            s.IsActive = dto.Status.Equals("Active", StringComparison.OrdinalIgnoreCase);
            s.UpdatedAt = DateTime.UtcNow;
            _shopRepo.Update(s);
            await _shopRepo.SaveChangesAsync(ct);
        }
    }

    public async Task VerifyShopAsync(Guid shopId, CancellationToken ct = default)
    {
        var s = await _shopRepo.GetByIdAsync(shopId, ct);
        if (s != null)
        {
            s.IsVerified = true;
            _shopRepo.Update(s);
            await _shopRepo.SaveChangesAsync(ct);
        }
    }

    public async Task<List<ShopSummaryDto>> GetShopsByKeeperAsync(Guid keeperId, CancellationToken ct = default)
    {
        return await _shopRepo.Query()
            .AsNoTracking()
            .Include(s => s.Category)
            .Where(s => s.KeeperId == keeperId)
            .Select(s => new ShopSummaryDto
            {
                Id = s.ShopId,
                Name = s.Name,
                BusinessName = string.Empty,
                Location = s.Address ?? "Unknown",
                Category = s.Category != null ? s.Category.Name : "None",
                Status = s.IsActive ? "Active" : "Inactive",
                IsVerified = s.IsVerified
            })
            .ToListAsync(ct);
    }

    public async Task AssignTagsAsync(Guid shopId, AssignTagsDto dto, CancellationToken ct = default)
    {
        var shop = await _shopRepo.GetByIdAsync(shopId, ct)
            ?? throw new KeyNotFoundException($"Shop {shopId} not found.");

        var requestedTagIds = dto.TagIds.Distinct().ToList();
        var tags = await _tagRepo.Query()
            .AsNoTracking()
            .Where(tag => requestedTagIds.Contains(tag.TagId) && tag.IsActive)
            .OrderBy(tag => tag.Name)
            .ToListAsync(ct);

        if (tags.Count != requestedTagIds.Count)
        {
            throw new InvalidOperationException("One or more tags do not exist or are inactive.");
        }

        shop.Tags = string.Join(",", tags.Select(tag => tag.Name));
        shop.TagsJson = JsonSerializer.Serialize(tags.Select(tag => new
        {
            tagId = tag.TagId,
            name = tag.Name,
            type = tag.Type,
            color = tag.Color
        }));
        shop.UpdatedAt = DateTime.UtcNow;

        _shopRepo.Update(shop);
        await _shopRepo.SaveChangesAsync(ct);
    }
}
