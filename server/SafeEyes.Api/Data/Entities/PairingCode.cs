namespace SafeEyes.Api.Data.Entities;

/// <summary>Mã ghép đôi 6 số, hết hạn sau 10 phút, dùng 1 lần (UC1.5, UC1.6). Bảng 3.4.</summary>
public class PairingCode
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    public required string Code { get; set; }
    public DateTime ExpiresAt { get; set; }
    /// <summary>Khác null nghĩa là mã đã dùng, hết hiệu lực.</summary>
    public DateTime? UsedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public ChildProfile Child { get; set; } = null!;
}
