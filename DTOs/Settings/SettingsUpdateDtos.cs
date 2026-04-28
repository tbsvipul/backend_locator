using System.ComponentModel.DataAnnotations;
using NaviDeals.AdminAPI.DTOs.System;

namespace NaviDeals.AdminAPI.DTOs.Settings;

public class UpdateSettingsDto
{
    [Required]
    public SystemConfigDto Config { get; set; } = new();
}

public class UpdateSecurityDto
{
    public bool Enforce2FA { get; set; }
    public int PasswordExpirationDays { get; set; }
}
