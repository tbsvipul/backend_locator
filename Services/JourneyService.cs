using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.DTOs.Users;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Services.Interfaces;
using System.Text.Json;

namespace NaviDeals.AdminAPI.Services;

public class JourneyService : IJourneyService
{
    private readonly AppDbContext _db;
    private readonly IFirestoreService _firestore;
    public JourneyService(AppDbContext db, IFirestoreService firestore) 
    { 
        _db = db; 
        _firestore = firestore; 
    }

    public async Task<Guid> StartJourneyAsync(Guid userId, StartJourneyDto dto)
    {
        var journey = new Journey
        {
            UserId = userId,
            StartName = dto.StartName,
            StartLat = dto.StartLat,
            StartLng = dto.StartLng,
            Type = dto.Type,
            Status = "active",
            TagsJson = JsonSerializer.Serialize(dto.Tags),
            StartTime = DateTime.UtcNow,
            EndName = dto.DestinationName,
            EndLat = dto.DestLat,
            EndLng = dto.DestLng,
        };

        _db.Journeys.Add(journey);
        await _db.SaveChangesAsync();
        await _firestore.SyncJourneyAsync(journey);
        return journey.JourneyId;
    }

    public async Task<List<JourneyRecommendationResponse>> GetNearByShopsAsync(Guid journeyId, double lat, double lng, double radiusKm = 5)
    {
        var journey = await _db.Journeys.FindAsync(journeyId);
        if (journey == null) return new List<JourneyRecommendationResponse>();

        var journeyTags = string.IsNullOrEmpty(journey.TagsJson) 
            ? new List<string>() 
            : JsonSerializer.Deserialize<List<string>>(journey.TagsJson) ?? new List<string>();

        var allShops = await _db.Shops.Include(s => s.Category).Where(s => s.IsActive).ToListAsync();

        var recommendations = allShops
            .Select(s => new {
                Shop = s,
                Distance = CalculateDistance(lat, lng, s.Latitude ?? 0, s.Longitude ?? 0),
                Tags = string.IsNullOrEmpty(s.TagsJson) 
                    ? new List<string> { s.Category?.Name ?? "" } 
                    : JsonSerializer.Deserialize<List<string>>(s.TagsJson) ?? new List<string>()
            })
            .Where(x => x.Distance <= radiusKm)
            .Where(x => journeyTags.Count == 0 || x.Tags.Any(t => journeyTags.Any(jt => jt.Equals(t, StringComparison.OrdinalIgnoreCase))))
            .OrderBy(x => x.Distance)
            .Select(x => new JourneyRecommendationResponse
            {
                ShopId = x.Shop.ShopId,
                Name = x.Shop.Name,
                Category = x.Shop.Category?.Name ?? "General",
                Latitude = x.Shop.Latitude ?? 0,
                Longitude = x.Shop.Longitude ?? 0,
                Distance = Math.Round(x.Distance, 2),
                Tags = x.Tags
            })
            .ToList();

        return recommendations;
    }

    public async Task EndJourneyAsync(Guid journeyId, EndJourneyDto dto)
    {
        var journey = await _db.Journeys.FindAsync(journeyId);
        if (journey != null)
        {
            journey.Status = "completed";
            journey.EndName = dto.EndName;
            journey.EndLat = dto.EndLat;
            journey.EndLng = dto.EndLng;
            journey.Distance = dto.Distance;
            journey.Duration = dto.Duration;
            journey.ShopsJson = JsonSerializer.Serialize(dto.ShopsEncountered);
            journey.EndTime = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            await _firestore.SyncJourneyAsync(journey);
        }
    }

    public async Task<List<JourneyHistoryDto>> GetUserJourneysAsync(Guid userId)
    {
        return await _db.Journeys
            .AsNoTracking()
            .Include(j => j.User)
            .Where(j => j.UserId == userId)
            .OrderByDescending(j => j.StartTime)
            .Select(j => new JourneyHistoryDto
            {
                JourneyId = j.JourneyId,
                UserId = j.UserId,
                UserEmail = j.User != null ? j.User.Email ?? string.Empty : string.Empty,
                Type = j.Type,
                StartName = j.StartName,
                StartLat = j.StartLat,
                StartLng = j.StartLng,
                EndName = j.EndName,
                EndLat = j.EndLat,
                EndLng = j.EndLng,
                StartTime = j.StartTime,
                EndTime = j.EndTime,
                Distance = j.Distance,
                Duration = j.Duration,
                Tags = DeserializeStringList(j.TagsJson),
                ShopsEncountered = DeserializeStringList(j.ShopsJson),
            })
            .ToListAsync();
    }

    private static List<string> DeserializeStringList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<string>();
        }

        return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
    }

    private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        var R = 6371; // km
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        lat1 = ToRadians(lat1);
        lat2 = ToRadians(lat2);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2) * Math.Cos(lat1) * Math.Cos(lat2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private double ToRadians(double deg) => deg * (Math.PI / 180);
}
