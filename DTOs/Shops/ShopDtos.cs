using System.ComponentModel.DataAnnotations;
using NaviDeals.AdminAPI.DTOs.Users;
using NaviDeals.AdminAPI.DTOs.Common;

namespace NaviDeals.AdminAPI.DTOs.Shops;

public class ShopListQueryDto : PaginationParams
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public Guid? KeeperId { get; set; }
}

public class CreateShopRequestDto
{
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [Phone]
    public string? PhoneNumber { get; set; }

    [EmailAddress]
    public string? Email { get; set; }
    public Guid KeeperId { get; set; }
    public Guid? CategoryId { get; set; }

    [Range(-90, 90)]
    public double? Latitude { get; set; }

    [Range(-180, 180)]
    public double? Longitude { get; set; }

    [Url]
    public string? ImageUrl { get; set; }
}

public class UpdateShopRequestDto
{
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [Phone]
    public string? PhoneNumber { get; set; }

    [EmailAddress]
    public string? Email { get; set; }
    public Guid? CategoryId { get; set; }

    [Range(-90, 90)]
    public double? Latitude { get; set; }

    [Range(-180, 180)]
    public double? Longitude { get; set; }

    [Url]
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; }
}

public class UpdateShopStatusDto
{
    public string Status { get; set; } = "Active"; // Active | Inactive | Flagged
}

public class ShopDetailDto
{
    public Guid ShopId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Address { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public Guid KeeperId { get; set; }
    public string KeeperName { get; set; } = string.Empty;
    public Guid? CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsVerified { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<OfferSummaryDto> Offers { get; set; } = new();
}
