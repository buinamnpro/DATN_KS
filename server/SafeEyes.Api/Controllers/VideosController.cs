using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeEyes.Api.Auth;
using SafeEyes.Api.Dtos;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Controllers;

/// <summary>Dịch vụ Videos (SOA): danh sách video được phép của từng trẻ (UC2).</summary>
[ApiController]
public class VideosController(IVideoService videos) : ControllerBase
{
    private const string ChildNotFound = "Không tìm thấy hồ sơ của con";

    /// <summary>UC2.1 bước 3 – Kiểm tra link và lấy xem trước. Chưa lưu gì.</summary>
    [HttpGet("api/videos/lookup")]
    [Authorize(Roles = AppRoles.Parent)]
    [ProducesResponseType<VideoPreviewResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Lookup([FromQuery] string? url, CancellationToken ct)
    {
        var result = await videos.LookupAsync(url, ct);
        return result.Status == VideoStatus.Success
            ? Ok(VideoPreviewResponse.From(result.Preview!))
            : Error(result.Status);
    }

    /// <summary>UC2.1 bước 5 – Thêm video cho các trẻ đã chọn. Trả kết quả riêng cho từng trẻ.</summary>
    [HttpPost("api/videos")]
    [Authorize(Roles = AppRoles.Parent)]
    [ProducesResponseType<AddVideoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Add(AddVideoRequest request, CancellationToken ct)
    {
        var result = await videos.AddAsync(User.GetParentId(), request.Url, request.ChildIds, ct);
        if (result.Status != VideoStatus.Success) return Error(result.Status);

        return Ok(new AddVideoResponse(VideoPreviewResponse.From(result.Preview!),
            result.Children!.Select(c => new AddVideoChildResult(c.ChildId, c.Outcome, VideoResponse.From(c.Video))).ToList()));
    }

    /// <summary>UC2.2 – Danh sách video của một trẻ, mới nhất ở trên.</summary>
    [HttpGet("api/children/{childId:int}/videos")]
    [Authorize(Roles = AppRoles.Parent)]
    [ProducesResponseType<List<VideoResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(int childId, CancellationToken ct)
    {
        var list = await videos.ListAsync(User.GetParentId(), childId, ct);
        return list is null
            ? Problem(title: ChildNotFound, statusCode: StatusCodes.Status404NotFound)
            : Ok(list.Select(VideoResponse.From).ToList());
    }

    /// <summary>UC2.3 – Xóa video khỏi danh sách (xóa mềm).</summary>
    [HttpDelete("api/children/{childId:int}/videos/{videoId:int}")]
    [Authorize(Roles = AppRoles.Parent)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Remove(int childId, int videoId, CancellationToken ct)
        => await videos.RemoveAsync(User.GetParentId(), childId, videoId, ct)
            ? NoContent()
            : Problem(title: "Không tìm thấy video", statusCode: StatusCodes.Status404NotFound);

    /// <summary>Q3-5 – Máy trẻ báo video không phát được; video bị ẩn khỏi máy trẻ.</summary>
    [HttpPost("api/devices/me/videos/{videoId:int}/unplayable")]
    [Authorize(Roles = AppRoles.Device)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkUnplayable(int videoId, CancellationToken ct)
        => await videos.MarkUnplayableAsync(User.GetDeviceId(), videoId, ct)
            ? NoContent()
            : Problem(title: "Không tìm thấy video", statusCode: StatusCodes.Status404NotFound);

    /// <summary>UC3.1 – Máy trẻ tải danh sách video được xem (lưới ảnh lớn).</summary>
    [HttpGet("api/devices/me/videos")]
    [Authorize(Roles = AppRoles.Device)]
    [ProducesResponseType<List<VideoResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListForDevice(CancellationToken ct)
        => Ok((await videos.ListForDeviceAsync(User.GetDeviceId(), ct)).Select(VideoResponse.From).ToList());

    /// <summary>Đổi lỗi nghiệp vụ thành mã HTTP + câu tiếng Việt cho app hiện ra.</summary>
    private ObjectResult Error(VideoStatus status) => status switch
    {
        VideoStatus.InvalidLink => Problem(title: "Link không hợp lệ, hãy dán link video YouTube",
            statusCode: StatusCodes.Status400BadRequest),
        VideoStatus.NotPlayable => Problem(title: "Video này không xem được trong ứng dụng",
            statusCode: StatusCodes.Status422UnprocessableEntity),
        VideoStatus.ChildNotFound => Problem(title: ChildNotFound, statusCode: StatusCodes.Status404NotFound),
        _ => Problem(title: "Không kết nối được, thử lại sau", statusCode: StatusCodes.Status503ServiceUnavailable),
    };
}
