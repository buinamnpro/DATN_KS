namespace SafeEyes.Api.Data.Entities;

/// <summary>Video YouTube được phép xem (UC2). Bảng 3.6.</summary>
public class AllowedVideo
{
    public int Id { get; set; }
    public int ChildId { get; set; }
    /// <summary>Mã video YouTube (11 ký tự), ví dụ "M7lc1UVf-VE".</summary>
    public required string YoutubeVideoId { get; set; }
    public required string Title { get; set; }
    public required string ChannelTitle { get; set; }
    public required string ThumbnailUrl { get; set; }
    public DateTime AddedAt { get; set; }
    /// <summary>Máy trẻ báo không phát được (Q3-5) → ẩn khỏi máy trẻ.</summary>
    public DateTime? UnplayableAt { get; set; }
    /// <summary>Xóa mềm (Q2-5): khác null → ẩn khỏi danh sách nhưng báo cáo cũ vẫn có tiêu đề.</summary>
    public DateTime? RemovedAt { get; set; }

    public ChildProfile Child { get; set; } = null!;
}
