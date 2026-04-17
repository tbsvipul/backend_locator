using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace NaviDeals.AdminAPI.Helpers;

/// <summary>
/// Extension methods for extracting user identity from JWT claims safely.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Safely extracts the user ID (Guid) from ClaimsPrincipal.
    /// Throws UnauthorizedAccessException if the claim is missing or invalid.
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(idClaim) || !Guid.TryParse(idClaim, out var userId))
            throw new UnauthorizedAccessException("Invalid or missing authentication token.");
        return userId;
    }
}
