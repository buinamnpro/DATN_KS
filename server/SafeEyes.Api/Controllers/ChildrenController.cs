using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeEyes.Api.Auth;
using SafeEyes.Api.Dtos;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Controllers;

/// <summary>
/// Dịch vụ Children (SOA): hồ sơ trẻ (UC1.4).
/// [Authorize] đặt ở cấp class: mọi API ở đây chỉ token phụ huynh gọi được.
/// Id phụ huynh luôn lấy từ token, không nhận từ app (AC10).
/// </summary>
[ApiController]
[Route("api/children")]
[Authorize(Roles = AppRoles.Parent)]
public class ChildrenController(IChildService children) : ControllerBase
{
    private const string AgeMessage = "Ứng dụng dành cho trẻ từ 4 đến 12 tuổi";
    private const string NotFoundMessage = "Không tìm thấy hồ sơ của con";

    [HttpGet]
    public async Task<ActionResult<List<ChildResponse>>> List(CancellationToken ct)
        => (await children.ListAsync(User.GetParentId(), ct)).Select(ChildResponse.From).ToList();

    [HttpPost]
    [ProducesResponseType<ChildResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(ChildRequest request, CancellationToken ct)
    {
        var result = await children.CreateAsync(User.GetParentId(), request.Name, request.BirthYear, ct);
        return result.Status == ChildStatus.Success
            ? StatusCode(StatusCodes.Status201Created, ChildResponse.From(result.Child!))
            : Problem(title: AgeMessage, statusCode: StatusCodes.Status400BadRequest);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<ChildResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, ChildRequest request, CancellationToken ct)
    {
        var result = await children.UpdateAsync(User.GetParentId(), id, request.Name, request.BirthYear, ct);
        return result.Status switch
        {
            ChildStatus.Success => Ok(ChildResponse.From(result.Child!)),
            ChildStatus.InvalidAge => Problem(title: AgeMessage, statusCode: StatusCodes.Status400BadRequest),
            _ => Problem(title: NotFoundMessage, statusCode: StatusCodes.Status404NotFound),
        };
    }

    /// <summary>UC4.1 – Xem cài đặt giám sát của một trẻ.</summary>
    [HttpGet("{id:int}/settings")]
    [ProducesResponseType<ChildSettingsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSettings(int id, CancellationToken ct)
        => await children.GetAsync(User.GetParentId(), id, ct) is { } child
            ? Ok(ChildSettingsDto.From(child))
            : Problem(title: NotFoundMessage, statusCode: StatusCodes.Status404NotFound);

    /// <summary>UC4.1 – Lưu cài đặt. Máy trẻ áp dụng ở lần tải cấu hình kế tiếp (trước video kế tiếp).</summary>
    [HttpPut("{id:int}/settings")]
    [ProducesResponseType<ChildSettingsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateSettings(int id, ChildSettingsDto request, CancellationToken ct)
    {
        var result = await children.UpdateSettingsAsync(User.GetParentId(), id, request.ToSettings(), ct);
        return result.Status switch
        {
            SettingsStatus.Success => Ok(ChildSettingsDto.From(result.Child!)),
            SettingsStatus.Invalid => Problem(title: result.Error, statusCode: StatusCodes.Status400BadRequest),
            _ => Problem(title: NotFoundMessage, statusCode: StatusCodes.Status404NotFound),
        };
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
        => await children.DeleteAsync(User.GetParentId(), id, ct) == ChildStatus.Success
            ? NoContent()
            : Problem(title: NotFoundMessage, statusCode: StatusCodes.Status404NotFound);
}
