using System.ComponentModel.DataAnnotations;

using NaviDeals.AdminAPI.Models.Enums;

namespace NaviDeals.AdminAPI.DTOs.Admin;

public class CreateAdminRequestDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = AdminRoles.Admin;
    public bool IsActive { get; set; } = true;
    public List<string>? Permissions { get; set; }
}

public class UpdateAdminRequestDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = AdminRoles.Admin;
    public bool IsActive { get; set; } = true;
    public List<string>? Permissions { get; set; }
}
public class UpdateAdminProfileDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
}
