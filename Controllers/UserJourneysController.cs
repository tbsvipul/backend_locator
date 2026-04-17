using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Users;
using NaviDeals.AdminAPI.Services.Interfaces;
using NaviDeals.AdminAPI.Helpers;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/user/journeys")]
[Authorize]
public class UserJourneysController : ControllerBase
{
    private readonly IJourneyService _journeyService;
    public UserJourneysController(IJourneyService journeyService) => _journeyService = journeyService;

    [HttpPost("start")]
    public async Task<IActionResult> StartJourney([FromBody] StartJourneyDto dto)
    {
        var userId = User.GetUserId();
        var journeyId = await _journeyService.StartJourneyAsync(userId, dto);
        return Ok(ApiResponse<object>.Ok(new { journeyId }, "Journey started successfully"));
    }

    [HttpGet]
    public async Task<IActionResult> GetJourneys()
    {
        var userId = User.GetUserId();
        var journeys = await _journeyService.GetUserJourneysAsync(userId);
        return Ok(ApiResponse<List<JourneyHistoryDto>>.Ok(journeys));
    }

    [HttpGet("{journeyId:guid}/near")]
    public async Task<IActionResult> GetNearbyShops(Guid journeyId, [FromQuery] double lat, [FromQuery] double lng, [FromQuery] double radius = 5)
    {
        var recommendations = await _journeyService.GetNearByShopsAsync(journeyId, lat, lng, radius);
        return Ok(ApiResponse<List<JourneyRecommendationResponse>>.Ok(recommendations));
    }

    [HttpPost("{journeyId:guid}/end")]
    public async Task<IActionResult> EndJourney(Guid journeyId, [FromBody] EndJourneyDto dto)
    {
        await _journeyService.EndJourneyAsync(journeyId, dto);
        return Ok(ApiResponse<object?>.Ok(null, "Journey completed successfully"));
    }
}
