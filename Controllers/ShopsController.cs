using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Shops;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/shops")]
[Authorize]
public class ShopsController : ControllerBase
{
    private readonly IShopService _shopService;
    public ShopsController(IShopService shopService) => _shopService = shopService;

    /// GET /api/v1/shops
    [HttpGet]
    [RequirePermission(Permissions.ShopsView)]
    public async Task<IActionResult> GetShops([FromQuery] PaginationParams paging)
        => Ok(await _shopService.GetShopsAsync(paging));

    /// GET /api/v1/shops/{shopId}
    [HttpGet("{shopId:guid}")]
    [RequirePermission(Permissions.ShopsView)]
    public async Task<IActionResult> GetShop(Guid shopId)
        => Ok(ApiResponse<ShopDetailDto>.Ok(await _shopService.GetShopAsync(shopId)));

    /// POST /api/v1/shops
    [HttpPost]
    [RequirePermission(Permissions.ShopsCreate)]
    public async Task<IActionResult> CreateShop([FromBody] CreateShopRequestDto dto)
    {
        var result = await _shopService.CreateShopAsync(dto);
        return Created("", ApiResponse<ShopDetailDto>.Ok(result));
    }

    /// PUT /api/v1/shops/{shopId}
    [HttpPut("{shopId:guid}")]
    [RequirePermission(Permissions.ShopsEdit)]
    public async Task<IActionResult> UpdateShop(Guid shopId, [FromBody] UpdateShopRequestDto dto)
    {
        await _shopService.UpdateShopAsync(shopId, dto);
        return NoContent();
    }

    /// DELETE /api/v1/shops/{shopId}
    [HttpDelete("{shopId:guid}")]
    [RequirePermission(Permissions.ShopsDelete)]
    public async Task<IActionResult> DeleteShop(Guid shopId)
    {
        await _shopService.DeleteShopAsync(shopId);
        return NoContent();
    }

    /// PUT /api/v1/shops/{shopId}/status
    [HttpPut("{shopId:guid}/status")]
    [RequirePermission(Permissions.ShopsEdit)]
    public async Task<IActionResult> UpdateStatus(Guid shopId, [FromBody] UpdateShopStatusDto dto)
    {
        await _shopService.UpdateShopStatusAsync(shopId, dto);
        return NoContent();
    }

    /// POST /api/v1/shops/{shopId}/verify
    [HttpPost("{shopId:guid}/verify")]
    [RequirePermission(Permissions.ShopsEdit)]
    public async Task<IActionResult> VerifyShop(Guid shopId)
    {
        await _shopService.VerifyShopAsync(shopId);
        return Ok(ApiResponse<object?>.Ok(null, "Shop verified successfully"));
    }

    /// GET /api/v1/shops/by-keeper/{keeperId}
    [HttpGet("by-keeper/{keeperId:guid}")]
    [RequirePermission(Permissions.ShopsView)]
    public async Task<IActionResult> GetShopsByKeeper(Guid keeperId)
        => Ok(ApiResponse<List<ShopSummaryDto>>.Ok(await _shopService.GetShopsByKeeperAsync(keeperId)));

    /// POST /api/v1/shops/{shopId}/tags
    [HttpPost("{shopId:guid}/tags")]
    [RequirePermission(Permissions.ShopsEdit)]
    public async Task<IActionResult> AssignTags(Guid shopId, [FromBody] AssignTagsDto dto)
    {
        await _shopService.AssignTagsAsync(shopId, dto);
        return NoContent();
    }
}
