using System.ComponentModel.DataAnnotations;
using SafeEyes.Api.Data.Entities;

namespace SafeEyes.Api.Dtos;

/// <summary>
/// Thêm / sửa hồ sơ trẻ (UC1.4). Tuổi 4–12 do service kiểm tra vì phụ thuộc "năm nay".
/// Việc gõ lại tên để xác nhận xóa (A4.2) do app kiểm tra trước khi gọi DELETE.
/// </summary>
public record ChildRequest(
    [Required(ErrorMessage = "Vui lòng nhập tên của con")]
    [MaxLength(50, ErrorMessage = "Tên tối đa 50 ký tự")]
    string Name,
    [Range(1900, 3000, ErrorMessage = "Năm sinh chưa hợp lệ")]
    int BirthYear);

/// <summary>Cài đặt giám sát (UC4.1). Phạm vi BR4.1 do service kiểm tra để có câu lỗi rõ ràng.</summary>
public record ChildSettingsDto(int WeekdayLimitMinutes, int WeekendLimitMinutes, int BreakIntervalMinutes, int DistanceThresholdCm)
{
    public static ChildSettingsDto From(ChildProfile c)
        => new(c.WeekdayLimitMinutes, c.WeekendLimitMinutes, c.BreakIntervalMinutes, c.DistanceThresholdCm);

    public Services.ChildSettings ToSettings()
        => new(WeekdayLimitMinutes, WeekendLimitMinutes, BreakIntervalMinutes, DistanceThresholdCm);
}

/// <summary>Hồ sơ trẻ trả về cho app (không có ParentId: app không cần, server đã biết qua token).</summary>
public record ChildResponse(int Id, string Name, int BirthYear, DateTime CreatedAt)
{
    public static ChildResponse From(ChildProfile c) => new(c.Id, c.Name, c.BirthYear, c.CreatedAt);
}
