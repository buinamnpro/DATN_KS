namespace SafeEyes.Api.Data.Entities;

/// <summary>Điện thoại phụ huynh nhận thông báo FCM (UC1.2, UC4.5). Bảng 3.2.</summary>
public class ParentDevice
{
    public int Id { get; set; }
    public int ParentId { get; set; }
    public required string FcmToken { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastSeenAt { get; set; }

    public ParentAccount Parent { get; set; } = null!;
}
