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
