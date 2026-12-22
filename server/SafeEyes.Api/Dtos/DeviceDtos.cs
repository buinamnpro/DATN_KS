using System.ComponentModel.DataAnnotations;
using SafeEyes.Api.Data.Entities;

namespace SafeEyes.Api.Dtos;

/// <summary>Mã ghép đôi trả cho phụ huynh (UC1.5): app hiện mã to + đếm ngược đến ExpiresAt.</summary>
public record PairingCodeResponse(string Code, DateTime ExpiresAt);

/// <summary>Máy trẻ gửi mã ghép đôi (UC1.6). DeviceName do app lấy từ hãng + đời máy, ví dụ "OPPO CPH2363".</summary>
public record PairRequest(
    [Required(ErrorMessage = "Vui lòng nhập mã ghép đôi")] string Code,
    [Required(ErrorMessage = "Thiếu tên máy")]
    [MaxLength(100, ErrorMessage = "Tên máy tối đa 100 ký tự")]
    string DeviceName);

/// <summary>
/// Kết quả ghép đôi: token thiết bị để máy trẻ lưu lại, và thông tin trẻ để hiện
/// "Đây là máy của …" (bước 4). Năm sinh dùng cho cách đo khoảng cách theo tuổi.
/// </summary>
public record PairResponse(string DeviceToken, int DeviceId, int ChildId, string ChildName, int ChildBirthYear);

/// <summary>
/// Cấu hình máy trẻ tải về khi mở app và trước mỗi video (UC3, A5.2).
/// PinHash là bản băm BCrypt (không phải PIN thật): máy so PIN ngay trên máy, không cần mạng (Q3-6).
/// Null khi phụ huynh chưa đặt PIN.
/// </summary>
/// <remarks>
/// Phần "hôm nay" (UC4.3): Today là ngày theo giờ Việt Nam của server; TodayLimitMinutes là giới hạn
/// ngày thường hoặc cuối tuần của ngày đó; WatchedSecondsToday cộng mọi máy của trẻ (BR4.4).
/// Thời gian còn lại = (TodayLimitMinutes + ExtensionMinutesToday) × 60 − WatchedSecondsToday − phần máy chưa gửi.
/// </remarks>
public record DeviceConfigResponse(int ChildId, string ChildName, int ChildBirthYear,
    int DistanceThresholdCm, int WeekdayLimitMinutes, int WeekendLimitMinutes, int BreakIntervalMinutes,
    string? PinHash, DateOnly Today, int TodayLimitMinutes, int WatchedSecondsToday, int ExtensionMinutesToday)
{
    public static DeviceConfigResponse From(ChildProfile c, Services.TodayUsage t) => new(c.Id, c.Name, c.BirthYear,
        c.DistanceThresholdCm, c.WeekdayLimitMinutes, c.WeekendLimitMinutes, c.BreakIntervalMinutes,
        c.Parent.PinHash, t.Date, t.LimitMinutes, t.WatchedSeconds, t.ExtensionMinutes);
}

/// <summary>Máy trẻ gửi một lần phụ huynh cho thêm giờ (UC4.4). GrantedAt gửi kèm múi giờ.</summary>
public record ExtensionRequest(int Minutes, DateTimeOffset GrantedAt);

/// <summary>Lần cho thêm đã lưu; Date là ngày được cộng thêm giờ (giờ Việt Nam).</summary>
public record ExtensionResponse(int Id, DateOnly Date, int Minutes)
{
    public static ExtensionResponse From(TimeExtension e) => new(e.Id, e.Date, e.Minutes);
}

/// <summary>Một máy trong danh sách "Máy của con" (UC1.7).</summary>
public record DeviceResponse(int Id, string DeviceName, DateTime CreatedAt, DateTime LastSeenAt)
{
    public static DeviceResponse From(Device d) => new(d.Id, d.DeviceName, d.CreatedAt, d.LastSeenAt);
}
