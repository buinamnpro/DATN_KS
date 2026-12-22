using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeEyes.Api.Auth;
using SafeEyes.Api.Dtos;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Controllers;

/// <summary>
/// Dịch vụ Devices (SOA): mã ghép đôi, ghép máy trẻ, xem/gỡ máy (UC1.5 – UC1.7).
/// Mỗi API ghi rõ ai được gọi: phụ huynh, máy trẻ, hay không cần token (chỉ API ghép đôi).
/// </summary>
[ApiController]
public class DevicesController(IPairingService pairing, IDeviceService devices, IWatchTimeService watchTime) : ControllerBase
{
    private const string ChildNotFound = "Không tìm thấy hồ sơ của con";

    /// <summary>UC1.5 – Tạo mã ghép đôi 6 số, hạn 10 phút. Mã cũ của trẻ hết hiệu lực.</summary>
    [HttpPost("api/children/{childId:int}/pairing-codes")]
    [Authorize(Roles = AppRoles.Parent)]
    [ProducesResponseType<PairingCodeResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreatePairingCode(int childId, CancellationToken ct)
    {
        var code = await pairing.CreateCodeAsync(User.GetParentId(), childId, ct);
        return code is null
            ? Problem(title: ChildNotFound, statusCode: StatusCodes.Status404NotFound)
            : StatusCode(StatusCodes.Status201Created, new PairingCodeResponse(code.Code, code.ExpiresAt));
    }

    /// <summary>
    /// UC1.6 – Máy trẻ nhập mã → nhận token thiết bị. Không cần token (máy chưa có gì);
    /// nếu máy gửi kèm token thiết bị cũ thì liên kết cũ được thay thế (E6.3).
    /// </summary>
    [HttpPost("api/devices/pair")]
    [AllowAnonymous]
    [ProducesResponseType<PairResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Pair(PairRequest request, CancellationToken ct)
    {
        // Khóa đếm số lần sai: địa chỉ IP của máy gọi (xem PairingAttemptLimiter).
        var clientKey = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var result = await pairing.PairAsync(request.Code, request.DeviceName, User.FindDeviceId(), clientKey, ct);

        return result.Status switch
        {
            PairStatus.Success => Ok(new PairResponse(result.DeviceToken!, result.DeviceId!.Value,
                result.Child!.Id, result.Child.Name, result.Child.BirthYear)),
            PairStatus.InvalidCode => Problem(title: "Mã không đúng hoặc đã hết hạn, nhờ bố mẹ tạo mã mới",
                statusCode: StatusCodes.Status400BadRequest),
            _ => Problem(title: "Thử lại sau 1 phút", statusCode: StatusCodes.Status429TooManyRequests),
        };
    }

    /// <summary>UC1.7 – Danh sách máy của một trẻ: tên máy, ngày ghép đôi, lần hoạt động gần nhất.</summary>
    [HttpGet("api/children/{childId:int}/devices")]
    [Authorize(Roles = AppRoles.Parent)]
    [ProducesResponseType<List<DeviceResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListDevices(int childId, CancellationToken ct)
    {
        var list = await devices.ListAsync(User.GetParentId(), childId, ct);
        return list is null
            ? Problem(title: ChildNotFound, statusCode: StatusCodes.Status404NotFound)
            : Ok(list.Select(DeviceResponse.From).ToList());
    }

    /// <summary>UC1.7 – Phụ huynh gỡ máy. Máy đó bị từ chối (401) từ lần gọi kế tiếp.</summary>
    [HttpDelete("api/devices/{id:int}")]
    [Authorize(Roles = AppRoles.Parent)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveDevice(int id, CancellationToken ct)
        => await devices.RemoveAsync(User.GetParentId(), id, ct)
            ? NoContent()
            : Problem(title: "Không tìm thấy máy", statusCode: StatusCodes.Status404NotFound);

    /// <summary>UC3 – Máy trẻ lấy ngưỡng khoảng cách, giới hạn giờ, chu kỳ nghỉ và bản băm PIN.</summary>
    [HttpGet("api/devices/me/config")]
    [Authorize(Roles = AppRoles.Device)]
    [ProducesResponseType<DeviceConfigResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConfig(CancellationToken ct)
    {
        var child = await devices.GetChildWithParentAsync(User.GetDeviceId(), ct);
        return Ok(DeviceConfigResponse.From(child, await watchTime.GetTodayAsync(child, ct)));
    }

    /// <summary>
    /// UC4.4 – Phụ huynh nhập PIN trên máy trẻ và cho thêm 15/30/60 phút. Lần đầu → 201;
    /// gửi lại đúng lần đó (sau khi mất mạng, E4.2) → 200, không cộng hai lần.
    /// </summary>
    [HttpPost("api/devices/me/extensions")]
    [Authorize(Roles = AppRoles.Device)]
    [ProducesResponseType<ExtensionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ExtensionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddExtension(ExtensionRequest request, CancellationToken ct)
    {
        var result = await watchTime.AddExtensionAsync(User.GetDeviceId(), request.Minutes, request.GrantedAt, ct);
        return result.Status switch
        {
            ExtensionStatus.Created => StatusCode(StatusCodes.Status201Created, ExtensionResponse.From(result.Extension!)),
            ExtensionStatus.AlreadySaved => Ok(ExtensionResponse.From(result.Extension!)),
            _ => Problem(title: result.Error, statusCode: StatusCodes.Status400BadRequest),
        };
    }

    /// <summary>A7.1 – Gỡ liên kết ngay trên máy trẻ (app đã hỏi PIN phụ huynh trước khi gọi).</summary>
    [HttpDelete("api/devices/me")]
    [Authorize(Roles = AppRoles.Device)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveThisDevice(CancellationToken ct)
    {
        await devices.RemoveSelfAsync(User.GetDeviceId(), ct);
        return NoContent();
    }
}
