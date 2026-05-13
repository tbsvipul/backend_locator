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

    [HttpGet]
    [RequirePermission(Permissions.ShopsView)]
    public async Task<IActionResult> GetShops([FromQuery] ShopListQueryDto query)
        => Ok(ApiResponse<PagedResponse<ShopSummaryDto>>.Ok(await _shopService.GetShopsAsync(query, HttpContext.RequestAborted)));

    [HttpGet("{shopId:guid}")]
    [RequirePermission(Permissions.ShopsView)]
    public async Task<IActionResult> GetShop(Guid shopId)
        => Ok(ApiResponse<ShopDetailDto>.Ok(await _shopService.GetShopAsync(shopId, HttpContext.RequestAborted)));

    [HttpPost]
    [RequirePermission(Permissions.ShopsCreate)]
    public async Task<IActionResult> CreateShop([FromBody] CreateShopRequestDto dto)
    {
        var result = await _shopService.CreateShopAsync(dto, HttpContext.RequestAborted);
        return Created("", ApiResponse<ShopDetailDto>.Ok(result));
    }

    [HttpPut("{shopId:guid}")]
    [RequirePermission(Permissions.ShopsEdit)]
    public async Task<IActionResult> UpdateShop(Guid shopId, [FromBody] UpdateShopRequestDto dto)
    {
        await _shopService.UpdateShopAsync(shopId, dto, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpDelete("{shopId:guid}")]
    [RequirePermission(Permissions.ShopsDelete)]
    public async Task<IActionResult> DeleteShop(Guid shopId)
    {
        await _shopService.DeleteShopAsync(shopId, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPut("{shopId:guid}/status")]
    [RequirePermission(Permissions.ShopsEdit)]
    public async Task<IActionResult> UpdateStatus(Guid shopId, [FromBody] UpdateShopStatusDto dto)
    {
        await _shopService.UpdateShopStatusAsync(shopId, dto, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost("{shopId:guid}/verify")]
    [RequirePermission(Permissions.ShopsApprove)]
    public async Task<IActionResult> VerifyShop(Guid shopId)
    {
        await _shopService.VerifyShopAsync(shopId, HttpContext.RequestAborted);
        return Ok(ApiResponse<object?>.Ok(null, "Shop verified successfully"));
    }

    [HttpGet("by-keeper/{keeperId:guid}")]
    [RequirePermission(Permissions.ShopsView)]
    public async Task<IActionResult> GetShopsByKeeper(Guid keeperId)
        => Ok(ApiResponse<List<ShopSummaryDto>>.Ok(await _shopService.GetShopsByKeeperAsync(keeperId, HttpContext.RequestAborted)));

    [HttpPost("{shopId:guid}/tags")]
    [RequirePermission(Permissions.ShopsEdit)]
    public async Task<IActionResult> AssignTags(Guid shopId, [FromBody] AssignTagsDto dto)
    {
        await _shopService.AssignTagsAsync(shopId, dto, HttpContext.RequestAborted);
        return NoContent();
    }
}
