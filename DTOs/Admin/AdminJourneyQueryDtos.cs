using NaviDeals.AdminAPI.DTOs.Common;

namespace NaviDeals.AdminAPI.DTOs.Admin;

public class AdminJourneyListQueryDto : PaginationParams
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Type { get; set; }
}
