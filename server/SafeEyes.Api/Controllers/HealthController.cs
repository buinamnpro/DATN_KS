using Microsoft.AspNetCore.Mvc;
using SafeEyes.Api.Dtos;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Controllers;

/// <summary>
/// API kỹ thuật để kiểm tra server còn sống và nối được CSDL
/// (dùng khi phát triển và khi triển khai lên máy chủ thật ở tuần 9).
/// </summary>
[ApiController]
[Route("api/health")]
public class HealthController(IHealthService healthService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<HealthResponse>> Get(CancellationToken cancellationToken)
    {
        var dbOk = await healthService.CanConnectToDatabaseAsync(cancellationToken);
        // Không nối được CSDL thì trả 503 để công cụ giám sát nhận ra ngay.
        var body = new HealthResponse(dbOk ? "ok" : "degraded", dbOk);
        return dbOk ? Ok(body) : StatusCode(StatusCodes.Status503ServiceUnavailable, body);
    }
}
