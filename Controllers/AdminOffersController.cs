using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Keepers;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;
using NaviDeals.AdminAPI.Models.Enums;
using NaviDeals.AdminAPI.Data;
using Microsoft.EntityFrameworkCore;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/admin/offers")]
[Authorize]
public class AdminOffersController : ControllerBase
{
    private readonly AppDbContext _db;
    public AdminOffersController(AppDbContext db) => _db = db;

    [HttpGet]
    [RequirePermission(Permissions.OffersView)]
    public async Task<IActionResult> GetAllOffers([FromQuery] string? search, [FromQuery] string? status)
    {
        var q = _db.Offers
            .AsNoTracking()
            .Include(o => o.Keeper)
            .Include(o => o.Shop)
            .AsQueryable();
        
        if (!string.IsNullOrEmpty(search))
            q = q.Where(o => o.Title.Contains(search) || (o.Keeper != null && o.Keeper.BusinessName.Contains(search)));
            
        if (!string.IsNullOrEmpty(status))
        {
            if (Enum.TryParse<OfferStatus>(status, true, out var s))
                q = q.Where(o => o.Status == s);
        }

        var offers = await q.ToListAsync();
        return Ok(ApiResponse<object>.Ok(offers.Select(o => new {
            id = o.OfferId,
            title = o.Title,
            keeperName = o.Keeper?.BusinessName ?? "Unknown",
            shopName = o.Shop?.Name ?? "General",
            status = o.Status.ToString(),
            redemptions = o.CurrentRedemptions,
            startDate = o.StartDate,
            endDate = o.EndDate,
            createdAt = o.CreatedAt
        })));
    }

    [HttpPut("{offerId:guid}/status")]
    [RequirePermission(Permissions.OffersEdit)]
    public async Task<IActionResult> UpdateStatus(Guid offerId, [FromBody] UpdateOfferStatusDto dto)
    {
        var offer = await _db.Offers.FindAsync(offerId);
        if (offer == null) return NotFound();

        if (Enum.TryParse<OfferStatus>(dto.Status, true, out var s))
        {
            offer.Status = s;
            await _db.SaveChangesAsync();
            return NoContent();
        }
        return BadRequest("Invalid status");
    }
}

public class UpdateOfferStatusDto
{
    public string Status { get; set; } = string.Empty;
}
