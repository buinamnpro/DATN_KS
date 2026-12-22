namespace SafeEyes.Api.Data.Entities;

/// <summary>Một phiên xem = một lần xem một video (UC3.6, Q3-7). Bảng 3.7.</summary>
public class WatchSession
{
    public int Id { get; set; }
    /// <summary>
    /// Mã phiên do máy trẻ tự tạo (UUID). Mất mạng thì máy gửi lại phiên,
    /// server thấy mã đã có thì không ghi trùng (Q10, D-1).
    /// </summary>
    public Guid ClientSessionId { get; set; }
    public int ChildId { get; set; }
    /// <summary>Máy đã phát; null khi máy đã bị gỡ (vẫn giữ lịch sử xem).</summary>
    public int? DeviceId { get; set; }
    public int AllowedVideoId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    /// <summary>Thời gian xem thực, chỉ tính lúc video đang phát (BR4.3).</summary>
    public int WatchedSeconds { get; set; }
    /// <summary>Khoảng cách trung bình lúc phát và thấy mặt (Q3-8); null nếu không đo được.</summary>
    public decimal? AvgDistanceCm { get; set; }

    public ChildProfile Child { get; set; } = null!;
    public Device? Device { get; set; }
    public AllowedVideo AllowedVideo { get; set; } = null!;
    public List<AlertEvent> Alerts { get; set; } = [];
}
