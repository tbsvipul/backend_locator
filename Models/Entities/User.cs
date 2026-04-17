namespace NaviDeals.AdminAPI.Models.Entities;

public class User
{
    public Guid UserId { get; set; } = Guid.NewGuid();
    public string? FirebaseUid { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public string? FcmToken { get; set; }
    public string Role { get; set; } = "customer"; // customer | keeper
    public bool IsActive { get; set; } = true;
    public double? LastLatitude { get; set; }
    public double? LastLongitude { get; set; }
    public string? PasswordHash { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}
