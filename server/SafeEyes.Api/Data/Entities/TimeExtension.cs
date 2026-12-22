namespace SafeEyes.Api.Data.Entities;

/// <summary>Một lần phụ huynh cho thêm giờ, chỉ có hiệu lực trong ngày đó (UC4.4). Bảng 3.9.</summary>
public class TimeExtension
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    /// <summary>Ngày áp dụng theo giờ Việt Nam.</summary>
    public DateOnly Date { get; set; }
    /// <summary>15, 30 hoặc 60 phút.</summary>
    public int Minutes { get; set; }
    public DateTime CreatedAt { get; set; }

    public ChildProfile Child { get; set; } = null!;
}
