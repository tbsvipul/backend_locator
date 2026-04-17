namespace NaviDeals.AdminAPI.DTOs.Admin;

public class AdminDashboardSummaryDto
{
    public int PendingKeepers { get; set; }
    public int PendingShops { get; set; }
    public int PendingOffers { get; set; }
    public int TotalUsers { get; set; }
    public decimal TotalPlatformSavings { get; set; }
}

public class ApprovalRequestDto
{
    public bool IsApproved { get; set; }
    public string? Reason { get; set; }
}

public class CreateRuleDto
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Group { get; set; }
    public string? Description { get; set; }
}

public class PushNotificationRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? TargetAudience { get; set; } // "all", "customers", "keepers"
}
