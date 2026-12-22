namespace SafeEyes.Api.Data.Entities;

/// <summary>Loại cảnh báo. Lưu dạng chữ trong CSDL để đọc thẳng được.</summary>
public enum AlertType
{
    /// <summary>Ngồi quá gần màn hình.</summary>
    TooClose,
    /// <summary>Không thấy mặt trẻ.</summary>
    NoFace,
    /// <summary>Nghỉ mắt 20-20-20.</summary>
    Break,
    /// <summary>Hết giờ xem trong ngày.</summary>
    TimeLimit,
}

/// <summary>Sự kiện cảnh báo trong một phiên xem (UC3.3, UC4.2, UC4.3). Bảng 3.8.</summary>
public class AlertEvent
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public AlertType Type { get; set; }
    public DateTime OccurredAt { get; set; }
    /// <summary>Khoảng cách nhỏ nhất, chỉ có với TooClose.</summary>
    public decimal? DistanceCm { get; set; }
    /// <summary>Video bị dừng bao lâu (TooClose, NoFace, Break).</summary>
    public int? DurationSeconds { get; set; }

    public WatchSession Session { get; set; } = null!;
}
