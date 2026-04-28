using System.ComponentModel.DataAnnotations;

namespace NaviDeals.AdminAPI.DTOs.Keepers;

public class ApproveKeeperDto
{
    public string? Notes { get; set; }
}

public class RejectKeeperDto
{
    [Required]
    public string Reason { get; set; } = string.Empty;
}

public class RequestInfoDto
{
    [Required]
    public string Message { get; set; } = string.Empty;
}

public class HoldApplicationDto
{
    public string? Reason { get; set; }
}

public class VerifyDocumentDto
{
    public bool IsVerified { get; set; }
    public string? Notes { get; set; }
}

public class ScheduleAuditDto
{
    public DateTime AuditDate { get; set; }
    public string? Notes { get; set; }
}

public class SuspendKeeperDto
{
    [Required]
    public string Reason { get; set; } = string.Empty;
}
