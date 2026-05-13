using Microsoft.EntityFrameworkCore;
using NaviDeals.AdminAPI.Data;
using NaviDeals.AdminAPI.Data.Interfaces;
using NaviDeals.AdminAPI.DTOs.Common;
using NaviDeals.AdminAPI.DTOs.Keepers;
using NaviDeals.AdminAPI.Models.Entities;
using NaviDeals.AdminAPI.Models.Enums;
using NaviDeals.AdminAPI.Services.Interfaces;

namespace NaviDeals.AdminAPI.Services;

public class KeeperService : IKeeperService
{
    private readonly IRepository<Keeper> _keeperRepo;
    private readonly ILogger<KeeperService> _logger;

    public KeeperService(IRepository<Keeper> keeperRepo, ILogger<KeeperService> logger)
    {
        _keeperRepo = keeperRepo;
        _logger = logger;
    }

    public async Task<PagedResponse<KeeperApplicationListItemDto>> GetPendingKeepersAsync(KeeperListQueryDto query, CancellationToken ct = default)
    {
        var keepersQuery = _keeperRepo.Query()
            .AsNoTracking()
            .Include(k => k.User)
            .Where(k => k.Status == KeeperStatus.PendingApproval);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            keepersQuery = keepersQuery.Where(k =>
                k.BusinessName.ToLower().Contains(search) ||
                (k.User != null && (
                    k.User.FirstName.ToLower().Contains(search) ||
                    k.User.LastName.ToLower().Contains(search) ||
                    ((k.User.Email ?? string.Empty).ToLower().Contains(search)))));
        }

        var totalCount = await keepersQuery.CountAsync(ct);
        var keepers = await keepersQuery
            .OrderByDescending(k => k.CreatedAt)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResponse<KeeperApplicationListItemDto>
        {
            Data = keepers.Select(MapKeeperListItem).ToList(),
            Pagination = new PaginationMeta
            {
                Page = query.PageNumber,
                PageSize = query.PageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<KeeperApplicationDetailDto> GetPendingKeeperDetailAsync(Guid keeperId, CancellationToken ct = default)
    {
        var keeper = await _keeperRepo.Query()
            .Include(k => k.User)
            .FirstOrDefaultAsync(k => k.KeeperId == keeperId, ct);

        if (keeper == null) throw new KeyNotFoundException($"Keeper {keeperId} not found.");
        return MapKeeperDetail(keeper);
    }

    public async Task ApproveKeeperAsync(Guid keeperId, ApproveKeeperDto dto, CancellationToken ct = default)
    {
        var keeper = await _keeperRepo.GetByIdAsync(keeperId, ct);
        if (keeper != null)
        {
            keeper.Status = KeeperStatus.Approved;
            keeper.ApprovedAt = DateTime.UtcNow;
            _keeperRepo.Update(keeper);
            await _keeperRepo.SaveChangesAsync(ct);
            _logger.LogInformation("Keeper {KeeperId} approved", keeperId);
        }
    }

    public async Task RejectKeeperAsync(Guid keeperId, RejectKeeperDto dto, CancellationToken ct = default)
    {
        var keeper = await _keeperRepo.GetByIdAsync(keeperId, ct);
        if (keeper != null)
        {
            keeper.Status = KeeperStatus.Rejected;
            keeper.RejectionReason = dto.Reason;
            keeper.UpdatedAt = DateTime.UtcNow;
            _keeperRepo.Update(keeper);
            await _keeperRepo.SaveChangesAsync(ct);
            _logger.LogInformation("Keeper {KeeperId} rejected. Reason: {Reason}", keeperId, dto.Reason);
        }
    }

    public async Task RequestMoreInfoAsync(Guid keeperId, RequestInfoDto dto, CancellationToken ct = default)
    {
        _ = await _keeperRepo.GetByIdAsync(keeperId, ct)
            ?? throw new KeyNotFoundException($"Keeper {keeperId} not found.");

        throw new NotSupportedException("Keeper request-more-info workflow is not available because there is no persisted admin review conversation model.");
    }

    public async Task HoldApplicationAsync(Guid keeperId, HoldApplicationDto dto, CancellationToken ct = default)
    {
        _ = await _keeperRepo.GetByIdAsync(keeperId, ct)
            ?? throw new KeyNotFoundException($"Keeper {keeperId} not found.");

        throw new NotSupportedException("Keeper hold workflow is not available because there is no persisted on-hold state in the current data model.");
    }

    public async Task VerifyDocumentAsync(Guid keeperId, Guid docId, VerifyDocumentDto dto, CancellationToken ct = default)
    {
        _ = await _keeperRepo.GetByIdAsync(keeperId, ct)
            ?? throw new KeyNotFoundException($"Keeper {keeperId} not found.");

        throw new NotSupportedException("Keeper document verification is not available because document review decisions are not persisted in the current data model.");
    }

    public async Task<PagedResponse<KeeperApplicationListItemDto>> GetVerifiedKeepersAsync(KeeperListQueryDto query, CancellationToken ct = default)
    {
        var keepersQuery = _keeperRepo.Query()
            .AsNoTracking()
            .Include(k => k.User)
            .Where(k => k.Status == KeeperStatus.Approved);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            keepersQuery = keepersQuery.Where(k =>
                k.BusinessName.ToLower().Contains(search) ||
                (k.User != null && (
                    k.User.FirstName.ToLower().Contains(search) ||
                    k.User.LastName.ToLower().Contains(search) ||
                    ((k.User.Email ?? string.Empty).ToLower().Contains(search)))));
        }

        var totalCount = await keepersQuery.CountAsync(ct);
        var keepers = await keepersQuery
            .OrderByDescending(k => k.ApprovedAt ?? k.UpdatedAt)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResponse<KeeperApplicationListItemDto>
        {
            Data = keepers.Select(MapKeeperListItem).ToList(),
            Pagination = new PaginationMeta
            {
                Page = query.PageNumber,
                PageSize = query.PageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<KeeperApplicationDetailDto> GetKeeperDetailAsync(Guid keeperId, CancellationToken ct = default)
    {
        var keeper = await _keeperRepo.Query()
            .Include(k => k.User)
            .Include(k => k.Shops)
            .FirstOrDefaultAsync(k => k.KeeperId == keeperId, ct);

        if (keeper == null) throw new KeyNotFoundException($"Keeper {keeperId} not found.");
        return MapKeeperDetail(keeper);
    }

    public async Task SuspendKeeperAsync(Guid keeperId, SuspendKeeperDto dto, CancellationToken ct = default)
    {
        var keeper = await _keeperRepo.GetByIdAsync(keeperId, ct);
        if (keeper != null)
        {
            keeper.Status = KeeperStatus.Suspended;
            keeper.RejectionReason = dto.Reason;
            keeper.UpdatedAt = DateTime.UtcNow;
            _keeperRepo.Update(keeper);
            await _keeperRepo.SaveChangesAsync(ct);
            _logger.LogInformation("Keeper {KeeperId} suspended. Reason: {Reason}", keeperId, dto.Reason);
        }
    }

    public async Task ScheduleAuditAsync(Guid keeperId, ScheduleAuditDto dto, CancellationToken ct = default)
    {
        _ = await _keeperRepo.GetByIdAsync(keeperId, ct)
            ?? throw new KeyNotFoundException($"Keeper {keeperId} not found.");

        throw new NotSupportedException("Keeper audit scheduling is not available because there is no persisted audit schedule model.");
    }

    private static KeeperApplicationListItemDto MapKeeperListItem(Keeper keeper)
    {
        return new KeeperApplicationListItemDto
        {
            Id = keeper.KeeperId,
            BusinessName = keeper.BusinessName,
            OwnerName = keeper.User != null ? $"{keeper.User.FirstName} {keeper.User.LastName}".Trim() : "Unknown",
            Email = keeper.User?.Email ?? "N/A",
            Category = keeper.BusinessLicense ?? "Unknown",
            AppliedDate = keeper.CreatedAt,
            Documents = BuildDocuments(keeper)
        };
    }

    private static KeeperApplicationDetailDto MapKeeperDetail(Keeper keeper)
    {
        return new KeeperApplicationDetailDto
        {
            Id = keeper.KeeperId,
            UserId = keeper.UserId,
            BusinessName = keeper.BusinessName,
            OwnerName = keeper.User != null ? $"{keeper.User.FirstName} {keeper.User.LastName}".Trim() : "Unknown",
            Email = keeper.User?.Email ?? "N/A",
            Category = keeper.BusinessLicense ?? "Unknown",
            AppliedDate = keeper.CreatedAt,
            Documents = BuildDocuments(keeper),
            BusinessLicense = keeper.BusinessLicense,
            GstNumber = keeper.GstNumber,
            PanNumber = keeper.PanNumber,
            SocialLinksJson = keeper.SocialLinksJson,
            Status = keeper.Status.ToString(),
            RejectionReason = keeper.RejectionReason,
            ApprovedAt = keeper.ApprovedAt
        };
    }

    private static List<KeeperDocumentDto> BuildDocuments(Keeper keeper)
    {
        if (string.IsNullOrWhiteSpace(keeper.DocumentData))
        {
            return new List<KeeperDocumentDto>();
        }

        var documentUrl = keeper.DocumentData.StartsWith("http", StringComparison.OrdinalIgnoreCase) ||
                          keeper.DocumentData.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
            ? keeper.DocumentData
            : $"data:application/octet-stream;base64,{keeper.DocumentData}";

        return new List<KeeperDocumentDto>
        {
            new()
            {
                Id = keeper.KeeperId.ToString(),
                Name = "Business Document",
                Type = "Primary",
                Url = documentUrl
            }
        };
    }
}
