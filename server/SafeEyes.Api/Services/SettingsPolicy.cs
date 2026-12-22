namespace SafeEyes.Api.Services;

/// <summary>Cài đặt giám sát của một trẻ (UC4.1).</summary>
public record ChildSettings(int WeekdayLimitMinutes, int WeekendLimitMinutes, int BreakIntervalMinutes, int DistanceThresholdCm);

/// <summary>
/// BR4.1: phạm vi cho phép của cài đặt. App đã giới hạn bằng thanh trượt (E1.1),
/// server vẫn kiểm tra lại vì không được tin dữ liệu từ app. CSDL còn có CHECK làm lớp chặn cuối.
/// </summary>
public static class SettingsPolicy
{
    public const int MinLimit = 15, MaxLimit = 240, LimitStep = 15;
    public const int MinBreak = 10, MaxBreak = 40;
    public const int MinThreshold = 25, MaxThreshold = 45;

    /// <summary>Trả câu lỗi tiếng Việt, hoặc null nếu hợp lệ.</summary>
    public static string? Validate(ChildSettings s)
    {
        if (!IsValidLimit(s.WeekdayLimitMinutes) || !IsValidLimit(s.WeekendLimitMinutes))
            return $"Giới hạn mỗi ngày từ {MinLimit} đến {MaxLimit} phút, theo bước {LimitStep} phút";
        if (s.BreakIntervalMinutes is < MinBreak or > MaxBreak)
            return $"Chu kỳ nghỉ mắt từ {MinBreak} đến {MaxBreak} phút";
        if (s.DistanceThresholdCm is < MinThreshold or > MaxThreshold)
            return $"Ngưỡng khoảng cách từ {MinThreshold} đến {MaxThreshold} cm";
        return null;
    }

    private static bool IsValidLimit(int m) => m is >= MinLimit and <= MaxLimit && m % LimitStep == 0;
}
