namespace SafeEyes.Api.Data.Entities;

/// <summary>Máy của trẻ đã ghép đôi (UC1.6, UC1.7). Id nằm trong token thiết bị. Bảng 3.5.</summary>
public class Device
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public required string DeviceName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastSeenAt { get; set; }

    public ChildProfile Child { get; set; } = null!;
}
