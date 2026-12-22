using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeEyes.Api.Auth;
using SafeEyes.Api.Dtos;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Controllers;

/// <summary>Dịch vụ Sessions (SOA): máy trẻ gửi phiên xem và cảnh báo (UC3.6).</summary>
[ApiController]
[Route("api/sessions")]
[Authorize(Roles = AppRoles.Device)]
public class SessionsController(ISessionService sessions) : ControllerBase
{
    /// <summary>
    /// Lưu một phiên xem kèm cảnh báo. Gửi lại cùng ClientSessionId (sau khi mất mạng) → 200,
    /// trả phiên đã lưu, không ghi trùng. Phiên mới → 201.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<SessionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<SessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Save(SessionRequest request, CancellationToken ct)
    {
        if (request.ClientSessionId == Guid.Empty)
            return Problem(title: "Thiếu mã phiên", statusCode: StatusCodes.Status400BadRequest);

        var result = await sessions.SaveAsync(User.GetDeviceId(), request.ToInput(), ct);
        return result.Status switch
        {
            SessionStatus.Created => StatusCode(StatusCodes.Status201Created, SessionResponse.From(result.Session!)),
            SessionStatus.AlreadySaved => Ok(SessionResponse.From(result.Session!)),
            SessionStatus.Invalid => Problem(title: result.Error, statusCode: StatusCodes.Status400BadRequest),
            SessionStatus.VideoNotFound => Problem(title: "Không tìm thấy video", statusCode: StatusCodes.Status404NotFound),
            _ => Problem(title: "Mã phiên đã được dùng", statusCode: StatusCodes.Status409Conflict),
        };
    }
}
