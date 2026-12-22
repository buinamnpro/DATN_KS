using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeEyes.Api.Auth;
using SafeEyes.Api.Dtos;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Controllers;

/// <summary>
/// Dịch vụ Reports (SOA): báo cáo thống kê (UC5). Chỉ token phụ huynh; chỉ xem con của mình (BR5.6).
/// Ngày truyền dạng "2026-12-22" theo giờ Việt Nam; bỏ trống = hôm nay.
/// </summary>
[ApiController]
[Route("api/children/{childId:int}")]
[Authorize(Roles = AppRoles.Parent)]
public class ReportsController(IReportService reports, TimeProvider clock) : ControllerBase
{
    private const string NotFoundMessage = "Không tìm thấy hồ sơ của con";
    private static readonly string RangeMessage =
        $"Khoảng ngày không hợp lệ (từ ngày phải trước đến ngày, tối đa {ReportService.MaxRangeDays} ngày)";

    /// <summary>UC5.1, UC5.2 – Số liệu từng ngày trong khoảng [from, to] và tổng kết.</summary>
    [HttpGet("reports")]
    [ProducesResponseType<ReportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Daily(int childId, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var (start, end) = (from ?? Today, to ?? from ?? Today);
        if (!ValidRange(start, end)) return Problem(title: RangeMessage, statusCode: StatusCodes.Status400BadRequest);
        return await reports.GetDailyAsync(User.GetParentId(), childId, start, end, ct) is { } result
            ? Ok(ReportResponse.Create(start, end, result))
            : NotFoundProblem();
    }

    /// <summary>UC5.1 – Video đã xem trong một ngày.</summary>
    [HttpGet("reports/videos")]
    [ProducesResponseType<List<VideoReportResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Videos(int childId, DateOnly? date, CancellationToken ct)
        => await reports.GetVideosAsync(User.GetParentId(), childId, date ?? Today, ct) is { } list
            ? Ok(list.Select(VideoReportResponse.From).ToList())
            : NotFoundProblem();

    /// <summary>UC5.3 – Danh sách cảnh báo, lọc theo loại (TooClose, NoFace, Break, TimeLimit, Extension).</summary>
    [HttpGet("alerts")]
    [ProducesResponseType<List<AlertReportResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Alerts(int childId, DateOnly? from, DateOnly? to, string? type, CancellationToken ct)
    {
        var (start, end) = (from ?? Today, to ?? from ?? Today);
        if (!ValidRange(start, end)) return Problem(title: RangeMessage, statusCode: StatusCodes.Status400BadRequest);
        ReportAlertType? filter = null;
        if (!string.IsNullOrEmpty(type))
        {
            // Chỉ nhận đúng tên loại (không nhận số) để tránh "type=7" lọt qua.
            if (!Enum.TryParse<ReportAlertType>(type, ignoreCase: true, out var parsed) || int.TryParse(type, out _))
                return Problem(title: "Loại cảnh báo không hợp lệ", statusCode: StatusCodes.Status400BadRequest);
            filter = parsed;
        }
        return await reports.GetAlertsAsync(User.GetParentId(), childId, start, end, filter, ct) is { } list
            ? Ok(list.Select(AlertReportResponse.From).ToList())
            : NotFoundProblem();
    }

    private DateOnly Today => DateOnly.FromDateTime(VietnamTime.Now(clock).DateTime);

    private static bool ValidRange(DateOnly from, DateOnly to)
        => from <= to && to.DayNumber - from.DayNumber < ReportService.MaxRangeDays;

    private ObjectResult NotFoundProblem() => Problem(title: NotFoundMessage, statusCode: StatusCodes.Status404NotFound);
}
