using System.ComponentModel.DataAnnotations;
using SafeEyes.Api.Data.Entities;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Dtos;

/// <summary>Thông tin xem trước khi dán link (UC2.1 bước 3): ảnh, tiêu đề, tên kênh.</summary>
public record VideoPreviewResponse(string YoutubeVideoId, string Title, string ChannelTitle, string ThumbnailUrl)
{
    public static VideoPreviewResponse From(VideoPreview p) => new(p.YoutubeVideoId, p.Title, p.ChannelTitle, p.ThumbnailUrl);
}

/// <summary>Thêm một video cho một hoặc nhiều trẻ (Q2-2).</summary>
public record AddVideoRequest(
    [Required(ErrorMessage = "Hãy dán link video YouTube")] string Url,
    [Required(ErrorMessage = "Hãy chọn ít nhất một bé")]
    [MinLength(1, ErrorMessage = "Hãy chọn ít nhất một bé")]
    List<int> ChildIds);

/// <summary>Một video trong danh sách "Video của con" (UC2.2). IsUnplayable → app hiện "⚠ Không xem được".</summary>
public record VideoResponse(int Id, string YoutubeVideoId, string Title, string ChannelTitle,
    string ThumbnailUrl, DateTime AddedAt, bool IsUnplayable)
{
    public static VideoResponse From(AllowedVideo v)
        => new(v.Id, v.YoutubeVideoId, v.Title, v.ChannelTitle, v.ThumbnailUrl, v.AddedAt, v.UnplayableAt is not null);
}

/// <summary>Kết quả cho từng bé: Added (đã thêm), Restored (khôi phục video đã xóa), AlreadyExists (đã có).</summary>
public record AddVideoChildResult(int ChildId, AddOutcome Outcome, VideoResponse Video);

public record AddVideoResponse(VideoPreviewResponse Video, List<AddVideoChildResult> Results);
