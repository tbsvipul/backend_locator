using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Keepers;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Helpers;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/keeper")]
[Authorize]
public class KeeperOffersController : ControllerBase
{
    private readonly IKeeperOfferService _offerService;

    public KeeperOffersController(IKeeperOfferService offerService) => _offerService = offerService;

    /// <summary>GET /api/v1/keeper/offers — List all offers.</summary>
    [HttpGet("offers")]
    public async Task<IActionResult> GetMyOffers()
    {
        var keeperId = User.GetUserId();
        var result = await _offerService.GetMyOffersAsync(keeperId);
        return Ok(ApiResponse<List<KeeperOfferDetailDto>>.Ok(result));
    }

    /// <summary>POST /api/v1/keeper/offer — Create new offer.</summary>
    [HttpPost("offer")]
    public async Task<IActionResult> CreateOffer([FromBody] CreateOfferDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            return BadRequest(ApiResponse<object>.Fail("VALIDATION_ERROR", "Offer title is required."));
        if (dto.EndDate <= dto.StartDate)
            return BadRequest(ApiResponse<object>.Fail("VALIDATION_ERROR", "End date must be after start date."));

        var keeperId = User.GetUserId();
        var offerId = await _offerService.CreateOfferAsync(keeperId, dto);
        return Created($"/api/v1/keeper/offer/{offerId}", ApiResponse<object>.Ok(new { offerId }, "Offer created"));
    }

    /// <summary>GET /api/v1/keeper/offer/{offerId} — Get offer details.</summary>
    [HttpGet("offer/{offerId:guid}")]
    public async Task<IActionResult> GetOffer(Guid offerId)
    {
        var offer = await _offerService.GetOfferDetailAsync(offerId);
        if (offer == null)
            return NotFound(ApiResponse<object>.Fail("NOT_FOUND", $"Offer {offerId} not found."));
        return Ok(ApiResponse<KeeperOfferDetailDto>.Ok(offer));
    }

    /// <summary>PUT /api/v1/keeper/offer/{offerId} — Update offer.</summary>
    [HttpPut("offer/{offerId:guid}")]
    public async Task<IActionResult> UpdateOffer(Guid offerId, [FromBody] CreateOfferDto dto)
    {
        await _offerService.UpdateOfferAsync(offerId, dto);
        return Ok(ApiResponse<object?>.Ok(null, "Offer updated"));
    }

    /// <summary>DELETE /api/v1/keeper/offer/{offerId} — Delete offer.</summary>
    [HttpDelete("offer/{offerId:guid}")]
    public async Task<IActionResult> DeleteOffer(Guid offerId)
    {
        await _offerService.DeleteOfferAsync(offerId);
        return Ok(ApiResponse<object?>.Ok(null, "Offer deleted"));
    }

    /// <summary>POST /api/v1/keeper/offer/bulk — Bulk upload offers (CSV).</summary>
    [HttpPost("offer/bulk")]
    public async Task<IActionResult> BulkUploadOffers(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(ApiResponse<object>.Fail("VALIDATION_ERROR", "CSV file is required."));

        var keeperId = User.GetUserId();
        using var stream = file.OpenReadStream();
        await _offerService.BulkUploadOffersAsync(keeperId, stream);
        return Ok(ApiResponse<object?>.Ok(null, "Bulk upload completed"));
    }
}
