using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data.Interfaces;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Moderation;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Services.Interfaces;

namespace NaviDeals.AdminAPI.Services;

public class ModerationService : IModerationService
{
    private readonly IRepository<ModerationQueueItem> _queueRepo;
    private readonly IRepository<UserReport> _reportRepo;

    public ModerationService(IRepository<ModerationQueueItem> queueRepo, IRepository<UserReport> reportRepo)
    {
        _queueRepo = queueRepo;
        _reportRepo = reportRepo;
    }

    public async Task<PagedResponse<ModerationQueueItemDto>> GetQueueAsync(ModerationQueueQueryDto query, CancellationToken ct = default)
    {
        var itemsQuery = _queueRepo.Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            itemsQuery = itemsQuery.Where(i =>
                i.Title.ToLower().Contains(search) ||
                (i.Preview != null && i.Preview.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            itemsQuery = itemsQuery.Where(i => i.Status == query.Status.ToLower());
        }

        if (!string.IsNullOrWhiteSpace(query.ContentType))
        {
            itemsQuery = itemsQuery.Where(i => i.ContentType == query.ContentType.ToLower());
        }

        var totalCount = await itemsQuery.CountAsync(ct);
        var items = await itemsQuery
            .OrderByDescending(i => i.SubmittedAt)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResponse<ModerationQueueItemDto>
        {
            Data = items.Select(MapModerationItem).ToList(),
            Pagination = new PaginationMeta
            {
                Page = query.PageNumber,
                PageSize = query.PageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<ModerationQueueItemDto> GetItemDetailAsync(Guid itemId, CancellationToken ct = default)
    {
        var item = await _queueRepo.GetByIdAsync(itemId, ct);
        if (item == null) throw new KeyNotFoundException($"Item {itemId} not found.");
        return MapModerationItem(item);
    }

    public async Task ApproveAsync(Guid itemId, ApproveDto dto, CancellationToken ct = default)
    {
        var item = await _queueRepo.GetByIdAsync(itemId, ct);
        if (item != null)
        {
            item.Status = "approved";
            _queueRepo.Update(item);
            await _queueRepo.SaveChangesAsync(ct);
        }
    }

    public async Task RejectAsync(Guid itemId, RejectDto dto, CancellationToken ct = default)
    {
        var item = await _queueRepo.GetByIdAsync(itemId, ct);
        if (item != null)
        {
            item.Status = "rejected";
            item.RejectionReason = dto.Reason;
            _queueRepo.Update(item);
            await _queueRepo.SaveChangesAsync(ct);
        }
    }

    public async Task EditContentAsync(Guid itemId, EditDto dto, CancellationToken ct = default)
    {
        var item = await _queueRepo.GetByIdAsync(itemId, ct);
        if (item == null) return;
        item.RejectionReason = dto.Notes;
        item.Status = "under_review";
        item.ReviewedAt = DateTime.UtcNow;
        _queueRepo.Update(item);
        await _queueRepo.SaveChangesAsync(ct);
    }

    public async Task EscalateAsync(Guid itemId, EscalateDto dto, CancellationToken ct = default)
    {
        var item = await _queueRepo.GetByIdAsync(itemId, ct);
        if (item == null) return;
        item.RejectionReason = dto.Reason;
        item.Status = "under_review";
        item.ReviewedAt = DateTime.UtcNow;
        _queueRepo.Update(item);
        await _queueRepo.SaveChangesAsync(ct);
    }

    public async Task HideAsync(Guid itemId, CancellationToken ct = default)
    {
        var item = await _queueRepo.GetByIdAsync(itemId, ct);
        if (item == null) return;
        item.Status = "rejected";
        item.ReviewedAt = DateTime.UtcNow;
        _queueRepo.Update(item);
        await _queueRepo.SaveChangesAsync(ct);
    }

    public async Task<object> GetReportsAsync(object query, CancellationToken ct = default)
    {
        var reports = await _reportRepo.GetAllAsync(ct);
        return new { success = true, data = reports, pagination = new { page = 1, totalCount = reports.Count() } };
    }

    public async Task DismissReportAsync(Guid reportId, DismissReportDto dto, CancellationToken ct = default)
    {
        var r = await _reportRepo.GetByIdAsync(reportId, ct);
        if (r != null)
        {
            r.Status = "dismissed";
            _reportRepo.Update(r);
            await _reportRepo.SaveChangesAsync(ct);
        }
    }

    public async Task TakeActionOnReportAsync(Guid reportId, ActionOnReportDto dto, CancellationToken ct = default)
    {
        var r = await _reportRepo.GetByIdAsync(reportId, ct);
        if (r != null)
        {
            r.Status = "actioned";
            _reportRepo.Update(r);
            await _reportRepo.SaveChangesAsync(ct);
        }
    }

    public async Task<object> GetStatsAsync(CancellationToken ct = default)
    {
        var pending = await _queueRepo.Query().CountAsync(m => m.Status == "pending", ct);
        var approved = await _queueRepo.Query().CountAsync(m => m.Status == "approved", ct);
        var rejected = await _queueRepo.Query().CountAsync(m => m.Status == "rejected", ct);
        return new { pending, approved, rejected };
    }

    private static ModerationQueueItemDto MapModerationItem(ModerationQueueItem item)
    {
        return new ModerationQueueItemDto
        {
            Id = item.ItemId,
            Type = item.ContentType,
            Content = item.Preview ?? item.Title,
            ReportedBy = item.SubmittedBy.ToString(),
            Reason = item.FlagReasons.FirstOrDefault() ?? item.RejectionReason ?? "Flagged",
            CreatedAt = item.SubmittedAt,
            Status = item.Status,
            ReferenceId = item.ReferenceId
        };
    }
}
