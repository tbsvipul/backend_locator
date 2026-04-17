using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NaviDeals.AdminAPI.DTOs.Common;

namespace NaviDeals.AdminAPI.Controllers;

[ApiController]
[Route("api/v1/health")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    [HttpGet("ping")]
    public IActionResult Ping()
    {
        return Ok(ApiResponse<object>.Ok(new 
        { 
            status = "Online", 
            timestamp = DateTime.UtcNow,
            serverIp = Request.Host.Host,
            port = Request.Host.Port
        }, "Backend is reachable"));
    }
}
