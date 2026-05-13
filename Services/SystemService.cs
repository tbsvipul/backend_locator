using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.Data.Interfaces;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.System;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Services.Interfaces;

namespace NaviDeals.AdminAPI.Services;

public class SystemService : ISystemService
{
    private readonly IRepository<ErrorLog> _errorRepo;
    private readonly IRepository<AuditLog> _auditRepo;
    private readonly AppDbContext _db; // Needed for health check CanConnect
    private readonly IConfiguration _config;

    public SystemService(IRepository<ErrorLog> errorRepo, IRepository<AuditLog> auditRepo, AppDbContext db, IConfiguration config)
    {
        _errorRepo = errorRepo;
        _auditRepo = auditRepo;
        _db = db;
        _config = config;
    }

    public async Task<object> GetHealthAsync(CancellationToken ct = default)
    {
        var dbHealthy = await _db.Database.CanConnectAsync(ct);
        return new { status = dbHealthy ? "healthy" : "degraded", database = dbHealthy ? "connected" : "failed", timestamp = DateTime.UtcNow };
    }

    public async Task<PagedResponse<ErrorLog>> GetErrorLogsAsync(PaginationParams paging, CancellationToken ct = default)
    {
        var query = _errorRepo.Query().AsNoTracking();
        var totalCount = await query.CountAsync(ct);
        var logs = await query.OrderByDescending(l => l.Timestamp)
            .Skip((paging.PageNumber - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .ToListAsync(ct);

        return new PagedResponse<ErrorLog>
        {
            Data = logs,
            Pagination = new PaginationMeta
            {
                Page = paging.PageNumber,
                PageSize = paging.PageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task ResolveErrorAsync(Guid logId, ResolveErrorDto dto, CancellationToken ct = default)
    {
        var log = await _errorRepo.GetByIdAsync(logId, ct);
        if (log != null)
        {
            log.Resolved = true;
            log.ResolvedAt = DateTime.UtcNow;
            _errorRepo.Update(log);
            await _errorRepo.SaveChangesAsync(ct);
        }
    }

    public async Task<object> GetApiPerformanceAsync(object query, CancellationToken ct = default)
    {
        var lastHour = DateTime.UtcNow.AddHours(-1);
        var recentErrors = await _db.ErrorLogs
            .AsNoTracking()
            .Where(log => log.Timestamp >= lastHour)
            .CountAsync(ct);

        var auditEvents = await _db.AuditLogs
            .AsNoTracking()
            .Where(log => log.Timestamp >= lastHour)
            .CountAsync(ct);

        return new
        {
            available = true,
            window = "last_hour",
            errorCount = recentErrors,
            auditEventCount = auditEvents,
            note = "Detailed request latency metrics are not persisted in the current deployment."
        };
    }

    public async Task<object> GetAlertsAsync(CancellationToken ct = default)
    {
        var criticalErrors = await _errorRepo.Query().CountAsync(l => l.Severity == "critical" && !l.Resolved, ct);
        return new { criticalErrors };
    }

    public async Task<PagedResponse<AuditLog>> GetAuditLogsAsync(PaginationParams paging, CancellationToken ct = default)
    {
        var query = _auditRepo.Query().Include(l => l.Admin).AsNoTracking();
        var totalCount = await query.CountAsync(ct);
        var logs = await query.OrderByDescending(l => l.Timestamp)
            .Skip((paging.PageNumber - 1) * paging.PageSize)
            .Take(paging.PageSize)
            .ToListAsync(ct);

        return new PagedResponse<AuditLog>
        {
            Data = logs,
            Pagination = new PaginationMeta
            {
                Page = paging.PageNumber,
                PageSize = paging.PageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task ToggleMaintenanceModeAsync(ToggleMaintenanceModeDto dto, CancellationToken ct = default)
    {
        var rule = await _db.PlatformRules.FirstOrDefaultAsync(r => r.Group == "System" && r.Key == "MaintenanceMode", ct);
        if (rule == null)
        {
            rule = new PlatformRule
            {
                Group = "System",
                Key = "MaintenanceMode",
                Value = dto.IsEnabled.ToString(),
                Description = dto.Reason,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _db.PlatformRules.Add(rule);
        }
        else
        {
            rule.Value = dto.IsEnabled.ToString();
            rule.Description = dto.Reason;
            rule.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(ct);
    }

    public Task<SystemConfigDto> GetConfigAsync(CancellationToken ct = default)
    {
        return Task.FromResult(new SystemConfigDto
        {
            BaseUrl = _config["AppSettings:BaseUrl"] ?? string.Empty,
            FirebaseProjectId = _config["Firebase:ProjectId"] ?? string.Empty,
            ApiVersion = "v1",
            Environment = _config["ASPNETCORE_ENVIRONMENT"] ?? "Production"
        });
    }
}
