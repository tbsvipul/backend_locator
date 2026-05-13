using System.ComponentModel.DataAnnotations;

namespace NaviDeals.AdminAPI.DTOs.Moderation;

public class ApproveDto
{
    public string? Notes { get; set; }
}

public class RejectDto
{
    [Required]
    public string Reason { get; set; } = string.Empty;
}

public class EditDto
{
    public string? Notes { get; set; }
}

public class EscalateDto
{
    [Required]
    public string Reason { get; set; } = string.Empty;
}

public class DismissReportDto
{
    public string? Reason { get; set; }
}

public class ActionOnReportDto
{
    [Required]
    public string Action { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class ModerationQueueQueryDto : NaviDeals.AdminAPI.DTOs.Common.PaginationParams
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? ContentType { get; set; }
}

public class ModerationQueueItemDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string ReportedBy { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid ReferenceId { get; set; }
}
