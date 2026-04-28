using System.ComponentModel.DataAnnotations;

namespace NaviDeals.AdminAPI.DTOs.Analytics;

public class GenerateCustomReportDto
{
    [Required]
    public string ReportQuery { get; set; } = string.Empty;
    public string? DateRange { get; set; }
    public string Format { get; set; } = "json";
}
