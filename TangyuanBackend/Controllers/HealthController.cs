using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TangyuanBackend.Dtos.Health;

namespace TangyuanBackend.Controllers;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("check")]
    public ActionResult<HealthCheckResponse> Check() =>
        Ok(new HealthCheckResponse(DateTimeOffset.UtcNow));
}
