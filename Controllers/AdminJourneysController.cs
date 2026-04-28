using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.Filters;
using NaviDeals.AdminAPI.Constants;
using System.Text.Json;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/admin/journeys")]
[Authorize]
public class AdminJourneysController : ControllerBase
{
    private readonly AppDbContext _db;
    public AdminJourneysController(AppDbContext db) => _db = db;

    /// <summary>List all journeys with optional search, status filter, and pagination.</summary>
    [HttpGet]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetJourneys(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] string? type,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var query = _db.Journeys.Include(j => j.User).AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(j =>
                (j.StartName != null && j.StartName.ToLower().Contains(term)) ||
                (j.EndName != null && j.EndName.ToLower().Contains(term)) ||
                (j.User != null && j.User.Email != null && j.User.Email.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(j => j.Status == status);

        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(j => j.Type == type);

        var totalCount = await query.CountAsync();
        var journeys = await query
            .OrderByDescending(j => j.StartTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(j => new AdminJourneyListDto
            {
                JourneyId = j.JourneyId,
                UserId = j.UserId,
                UserEmail = j.User != null ? j.User.Email ?? "" : "",
                UserName = j.User != null ? $"{j.User.FirstName} {j.User.LastName}" : "Unknown",
                Type = j.Type,
                Status = j.Status,
                StartName = j.StartName,
                EndName = j.EndName,
                Distance = j.Distance,
                Duration = j.Duration,
                OffersRedeemed = j.OffersRedeemed,
                TotalSavings = j.TotalSavings,
                StartTime = j.StartTime,
                EndTime = j.EndTime
            })
            .ToListAsync();

        return Ok(ApiResponse<object>.Ok(new
        {
            data = journeys,
            pagination = new { page, pageSize, totalCount, totalPages = (int)Math.Ceiling((double)totalCount / pageSize) }
        }));
    }

    /// <summary>Get a single journey with full detail.</summary>
    [HttpGet("{journeyId:guid}")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> GetJourneyDetail(Guid journeyId)
    {
        var j = await _db.Journeys.Include(j => j.User).FirstOrDefaultAsync(j => j.JourneyId == journeyId);
        if (j == null) return NotFound(ApiResponse<object?>.Fail("NOT_FOUND", "Journey not found"));

        var detail = new AdminJourneyDetailDto
        {
            JourneyId = j.JourneyId,
            UserId = j.UserId,
            UserEmail = j.User?.Email ?? "",
            UserName = j.User != null ? $"{j.User.FirstName} {j.User.LastName}" : "Unknown",
            Type = j.Type,
            Status = j.Status,
            StartName = j.StartName,
            EndName = j.EndName,
            StartLat = j.StartLat,
            StartLng = j.StartLng,
            EndLat = j.EndLat,
            EndLng = j.EndLng,
            Distance = j.Distance,
            Duration = j.Duration,
            OffersRedeemed = j.OffersRedeemed,
            TotalSavings = j.TotalSavings,
            LikesCount = j.LikesCount,
            ViewsCount = j.ViewsCount,
            StartTime = j.StartTime,
            EndTime = j.EndTime,
            Tags = DeserializeList(j.TagsJson),
            ShopsEncountered = DeserializeList(j.ShopsJson),
            Path = DeserializePath(j.PathJson)
        };

        return Ok(ApiResponse<AdminJourneyDetailDto>.Ok(detail));
    }

    /// <summary>Delete a journey record.</summary>
    [HttpDelete("{journeyId:guid}")]
    [RequirePermission(Permissions.AnalyticsView)]
    public async Task<IActionResult> DeleteJourney(Guid journeyId)
    {
        var journey = await _db.Journeys.FindAsync(journeyId);
        if (journey == null) return NotFound(ApiResponse<object?>.Fail("NOT_FOUND", "Journey not found"));

        _db.Journeys.Remove(journey);
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object?>.Ok(null, "Journey deleted successfully"));
    }

    private static List<string> DeserializeList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        return JsonSerializer.Deserialize<List<string>>(json) ?? new();
    }

    private static List<double[]> DeserializePath(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        return JsonSerializer.Deserialize<List<double[]>>(json) ?? new();
    }
}
