using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;
using NaviDeals.AdminAPI.Constants;

namespace NaviDeals.AdminAPI.Filters;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class RequirePermissionAttribute : Attribute, IAuthorizationFilter
{
    private readonly string _permission;

    public RequirePermissionAttribute(string permission) => _permission = permission;

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        // 1. SuperAdmin Bypass
        if (user.IsInRole(Roles.SuperAdmin))
        {
            return;
        }

        // 2. Permission Check
        var permissions = user.FindFirst("permissions")?.Value?.Split(',') ?? Array.Empty<string>();
        if (!permissions.Contains(_permission))
        {
            context.Result = new ForbidResult();
        }
    }
}
