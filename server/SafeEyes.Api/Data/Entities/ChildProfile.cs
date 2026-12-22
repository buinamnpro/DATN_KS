namespace SafeEyes.Api.Data.Entities;

/// <summary>Hồ sơ trẻ và cài đặt giám sát (UC1.4, UC4.1). Bảng 3.3.</summary>
public class ChildProfile
{
    // Giá trị mặc định và khoảng cho phép theo Q4-1 và tổng quan Q7.
    public const int DefaultWeekdayLimitMinutes = 60;
    public const int DefaultWeekendLimitMinutes = 90;
    public const int DefaultBreakIntervalMinutes = 20;
    public const int DefaultDistanceThresholdCm = 30;

    public int Id { get; set; }
    public int ParentId { get; set; }
    public required string Name { get; set; }
    /// <summary>Năm sinh (tuổi 4–12), dùng cho cách đo khoảng cách theo tuổi.</summary>
    public short BirthYear { get; set; }
    public int WeekdayLimitMinutes { get; set; } = DefaultWeekdayLimitMinutes;
    public int WeekendLimitMinutes { get; set; } = DefaultWeekendLimitMinutes;
    public int BreakIntervalMinutes { get; set; } = DefaultBreakIntervalMinutes;
    public int DistanceThresholdCm { get; set; } = DefaultDistanceThresholdCm;
    public DateTime CreatedAt { get; set; }

    public ParentAccount Parent { get; set; } = null!;
    public List<PairingCode> PairingCodes { get; set; } = [];
    public List<Device> Devices { get; set; } = [];
    public List<AllowedVideo> Videos { get; set; } = [];
    public List<WatchSession> Sessions { get; set; } = [];
    public List<TimeExtension> TimeExtensions { get; set; } = [];
}
