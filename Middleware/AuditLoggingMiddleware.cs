using System.Security.Claims;
using NaviDeals.AdminAPI.Services.Interfaces;

namespace NaviDeals.AdminAPI.Middleware;

public class AuditLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditLoggingMiddleware> _logger;
    private static readonly string[] AuditMethods = { "POST", "PUT", "DELETE", "PATCH" };

    public AuditLoggingMiddleware(
        RequestDelegate next,
        ILogger<AuditLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IAuditService auditService)
    {
        await _next(context);

        if (AuditMethods.Contains(context.Request.Method) &&
            context.Response.StatusCode is >= 200 and < 300 &&
            context.User.Identity?.IsAuthenticated == true)
        {
            var role = context.User.FindFirst(ClaimTypes.Role)?.Value;
            if (string.IsNullOrWhiteSpace(role) ||
                !role.Contains("admin", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var adminId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (adminId != null && Guid.TryParse(adminId, out var parsedAdminId))
            {
                try
                {
                    await auditService.LogAsync(
                        adminId: parsedAdminId,
                        action: $"{context.Request.Method} {context.Request.Path}",
                        targetEntity: ExtractEntity(context.Request.Path),
                        targetId: ExtractId(context.Request.Path),
                        ipAddress: context.Connection.RemoteIpAddress?.ToString(),
                        userAgent: context.Request.Headers.UserAgent.ToString()
                    );
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Audit logging skipped for {Method} {Path}",
                        context.Request.Method,
                        context.Request.Path);
                }
            }
        }
    }

    private static string ExtractEntity(string path)
    {
        var parts = path.ToString().Split('/');
        return parts.Length > 4 ? parts[4] : "unknown";
    }

    private static string ExtractId(string path)
    {
        var parts = path.ToString().Split('/');
        return parts.Length > 5 ? parts[5] : "N/A";
    }
}
