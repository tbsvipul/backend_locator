using Microsoft.EntityFrameworkCore;
using System.Text;
using NaviDeals.AdminAPI.Data.Interfaces;
using NaviDeals.AdminAPI.DTOs.Admin;
using NaviDeals.AdminAPI.DTOs.Analytics;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Models.Enums;
using NaviDeals.AdminAPI.Services.Interfaces;

namespace NaviDeals.AdminAPI.Services;

public class AnalyticsService : IAnalyticsService
{
    private readonly IRepository<User> _userRepo;
    private readonly IRepository<Keeper> _keeperRepo;
    private readonly IRepository<Shop> _shopRepo;
    private readonly IRepository<Journey> _journeyRepo;
    private readonly IRepository<Redemption> _redemptionRepo;
    private readonly IRepository<ModerationQueueItem> _moderationRepo;

    public AnalyticsService(
        IRepository<User> userRepo,
        IRepository<Keeper> keeperRepo,
        IRepository<Shop> shopRepo,
        IRepository<Journey> journeyRepo,
        IRepository<Redemption> redemptionRepo,
        IRepository<ModerationQueueItem> moderationRepo)
    {
        _userRepo = userRepo;
        _keeperRepo = keeperRepo;
        _shopRepo = shopRepo;
        _journeyRepo = journeyRepo;
        _redemptionRepo = redemptionRepo;
        _moderationRepo = moderationRepo;
    }

    public async Task<object> GetUserAnalyticsAsync(object? query, CancellationToken ct = default)
    {
        var totalTask = _userRepo.Query().CountAsync(ct);
        var activeTask = _userRepo.Query().CountAsync(u => u.IsActive, ct);
        var customersTask = _userRepo.Query().CountAsync(u => u.Role == "customer", ct);
        var keepersTask = _userRepo.Query().CountAsync(u => u.Role == "keeper", ct);

        await Task.WhenAll(totalTask, activeTask, customersTask, keepersTask);

        return new
        {
            totalUsers = totalTask.Result,
            activeUsers = activeTask.Result,
            customers = customersTask.Result,
            keepers = keepersTask.Result
        };
    }

    public async Task<object> GetJourneyAnalyticsAsync(object? query, CancellationToken ct = default)
    {
        var rangeStr = query?.ToString() ?? "month";
        var daysBack = rangeStr switch { "week" => 7, "year" => 365, _ => 30 };
        var since = DateTime.UtcNow.AddDays(-daysBack);

        var allJourneys = await _journeyRepo.Query().AsNoTracking().ToListAsync(ct);
        var rangeJourneys = allJourneys.Where(j => j.StartTime >= since).ToList();

        var totalJourneys = allJourneys.Count;
        var activeJourneys = allJourneys.Count(j => j.Status == "active");
        var completedJourneys = allJourneys.Count(j => j.Status == "completed");
        var totalDist = allJourneys.Sum(j => j.Distance);
        var avgDist = totalJourneys > 0 ? totalDist / totalJourneys : 0;
        var avgDurMin = totalJourneys > 0 ? allJourneys.Average(j => j.Duration) / 60.0 : 0;
        var totalOffers = allJourneys.Sum(j => j.OffersRedeemed);
        var totalSavings = allJourneys.Sum(j => j.TotalSavings);

        var timeSeries = Enumerable.Range(0, daysBack)
            .Select(i => since.AddDays(i).Date)
            .Select(date => new JourneyTimeSeriesPoint
            {
                Date = date.ToString("yyyy-MM-dd"),
                Count = rangeJourneys.Count(j => j.StartTime.Date == date),
                TotalDistance = Math.Round(rangeJourneys.Where(j => j.StartTime.Date == date).Sum(j => j.Distance), 2)
            })
            .ToList();

        var userIds = allJourneys.Select(j => j.UserId).Distinct().ToList();
        var users = await _userRepo.Query().AsNoTracking().Where(u => userIds.Contains(u.UserId)).ToListAsync(ct);

        return new JourneyAnalyticsResponseDto
        {
            Summary = new JourneyAnalyticsSummaryDto
            {
                TotalJourneys = totalJourneys,
                ActiveJourneys = activeJourneys,
                CompletedJourneys = completedJourneys,
                TotalDistanceKm = Math.Round(totalDist, 2),
                AvgDistanceKm = Math.Round(avgDist, 2),
                AvgDurationMinutes = Math.Round(avgDurMin, 1),
                TotalOffersRedeemed = totalOffers,
                TotalSavings = totalSavings
            },
            TimeSeries = timeSeries,
            Recent = allJourneys.OrderByDescending(j => j.StartTime).Take(20).Select(j =>
            {
                var user = users.FirstOrDefault(u => u.UserId == j.UserId);
                return new AdminJourneyListDto
                {
                    JourneyId = j.JourneyId,
                    UserId = j.UserId,
                    UserEmail = user?.Email ?? "",
                    UserName = user != null ? $"{user.FirstName} {user.LastName}" : "Unknown",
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
                };
            }).ToList()
        };
    }

    public async Task<object> GetRevenueAnalyticsAsync(object? query, CancellationToken ct = default)
    {
        var totalSavings = await _redemptionRepo.Query().SumAsync(r => r.SavedAmount ?? 0, ct);
        return new { totalPlatformSavings = totalSavings, estimatedRevenue = totalSavings * 0.1m };
    }

    public async Task<object> GetRealTimeMetricsAsync(CancellationToken ct = default)
    {
        var hourAgo = DateTime.UtcNow.AddHours(-1);
        var recentLogins = await _userRepo.Query().CountAsync(u => u.LastLoginAt > hourAgo, ct);
        return new
        {
            activeUsersLastHour = recentLogins,
            currentRequestsPerMinute = (int?)null,
            requestsPerMinuteAvailable = false
        };
    }

    public async Task<object> GetPrebuiltReportAsync(string reportType, object? query, string format, CancellationToken ct = default)
    {
        var normalizedReportType = reportType.Trim().ToLowerInvariant();
        var normalizedFormat = format.Trim().ToLowerInvariant();

        object payload = normalizedReportType switch
        {
            "users" => await GetUserAnalyticsAsync(query, ct),
            "journeys" => await GetJourneyAnalyticsAsync(query, ct),
            "revenue" => await GetRevenueAnalyticsAsync(query, ct),
            "dashboard" => await GetFullDashboardAsync(ct),
            _ => throw new NotSupportedException($"Prebuilt report '{reportType}' is not available.")
        };

        if (normalizedFormat == "csv")
        {
            return BuildSingleObjectCsv(normalizedReportType, payload);
        }

        return payload;
    }

    public Task<object> GenerateCustomReportAsync(GenerateCustomReportDto dto, CancellationToken ct = default)
    {
        var normalizedFormat = dto.Format.Trim().ToLowerInvariant();
        if (normalizedFormat == "csv")
        {
            var csv = "available,message,query" + Environment.NewLine +
                      $"false,\"Custom analytics reports are not implemented for this deployment.\",\"{dto.ReportQuery.Replace("\"", "\"\"")}\"";
            return Task.FromResult<object>(Encoding.UTF8.GetBytes(csv));
        }

        return Task.FromResult<object>(new
        {
            available = false,
            message = "Custom analytics reports are not implemented for this deployment.",
            query = dto.ReportQuery,
            dateRange = dto.DateRange
        });
    }

    public async Task<object> GetFullDashboardAsync(CancellationToken ct = default)
    {
        var totalSavings = await _redemptionRepo.Query().SumAsync(r => r.SavedAmount ?? 0, ct);
        var totalUsers = await _userRepo.Query().CountAsync(ct);
        var totalKeepers = await _keeperRepo.Query().CountAsync(ct);
        var totalShops = await _shopRepo.Query().CountAsync(ct);
        var pendingModeration = await _moderationRepo.Query().CountAsync(m => m.Status == "pending", ct);

        return new
        {
            totalUsers,
            totalKeepers,
            totalShops,
            pendingModeration,
            totalRevenue = totalSavings * 0.1m,
            totalPlatformSavings = totalSavings,
            totalRedemptions = await _redemptionRepo.Query().CountAsync(ct)
        };
    }

    private static byte[] BuildSingleObjectCsv(string reportType, object payload)
    {
        var properties = payload.GetType().GetProperties();
        var header = string.Join(",", properties.Select(property => property.Name));
        var values = string.Join(",", properties.Select(property => EscapeCsv(property.GetValue(payload))));
        var content = $"reportType{(properties.Length > 0 ? "," : string.Empty)}{header}{Environment.NewLine}{EscapeCsv(reportType)}{(properties.Length > 0 ? "," : string.Empty)}{values}";
        return Encoding.UTF8.GetBytes(content);
    }

    private static string EscapeCsv(object? value)
    {
        if (value == null)
        {
            return string.Empty;
        }

        var text = value switch
        {
            string s => s,
            _ => value.ToString() ?? string.Empty
        };

        if (text.Contains(',') || text.Contains('"') || text.Contains('\n'))
        {
            return $"\"{text.Replace("\"", "\"\"")}\"";
        }

        return text;
    }
}
