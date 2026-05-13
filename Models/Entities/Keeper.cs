using System.ComponentModel.DataAnnotations.Schema;
using NaviDeals.AdminAPI.Models.Enums;

namespace NaviDeals.AdminAPI.Models.Entities;

public class Keeper
{
    public Guid KeeperId { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string BusinessName { get; set; } = string.Empty;
    public string? BusinessLicense { get; set; }
    public string? GstNumber { get; set; }
    public string? PanNumber { get; set; }
    public string? DocumentData { get; set; }
    public string? SocialLinksJson { get; set; }
    public KeeperStatus Status { get; set; } = KeeperStatus.PendingApproval;
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAt { get; set; }

    public User? User { get; set; }
    public ICollection<Shop> Shops { get; set; } = new List<Shop>();

    [NotMapped]
    public string? DocumentUrl
    {
        get => DocumentData;
        set => DocumentData = value;
    }
}
