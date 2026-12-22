namespace SafeEyes.Api.Services;

/// <summary>
/// CSDL lưu giờ UTC; khi cần "hôm nay", "năm nay" theo người dùng thì đổi sang giờ Việt Nam (BR5.1).
/// Việt Nam luôn là UTC+7, không đổi giờ mùa hè, nên cộng cố định 7 tiếng là đủ.
/// </summary>
public static class VietnamTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(7);

    public static DateTimeOffset Now(TimeProvider clock) => clock.GetUtcNow().ToOffset(Offset);
}

public static class ClockExtensions
{
    /// <summary>
    /// Giờ UTC hiện tại, cắt bỏ phần lẻ giây. Cột DATETIME chỉ lưu đến giây (MySQL còn làm tròn),
    /// nên cắt trước khi lưu để giá trị trả về cho app khớp đúng với giá trị trong CSDL.
    /// </summary>
    public static DateTime UtcNowToSecond(this TimeProvider clock)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
    }
}
