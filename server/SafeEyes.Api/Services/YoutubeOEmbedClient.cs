using System.Net;
using System.Text.Json.Serialization;

namespace SafeEyes.Api.Services;

public enum OEmbedStatus
{
    Found,
    /// <summary>E1.2: video không tồn tại, riêng tư, hoặc chủ kênh không cho nhúng.</summary>
    NotPlayable,
    /// <summary>E1.4: không gọi được YouTube (mất mạng, quá thời gian, YouTube lỗi).</summary>
    Unavailable,
}

public record OEmbedResult(OEmbedStatus Status, string Title = "", string ChannelTitle = "", string ThumbnailUrl = "");

/// <summary>
/// Hỏi YouTube thông tin một video qua oEmbed (Q2-1: server gọi, không cần khóa API).
/// Tách thành interface để unit test thay bằng bản giả, không phải gọi mạng thật.
/// </summary>
public interface IYoutubeOEmbedClient
{
    Task<OEmbedResult> GetAsync(string videoId, CancellationToken ct = default);
}

public class YoutubeOEmbedClient(HttpClient http, ILogger<YoutubeOEmbedClient> logger) : IYoutubeOEmbedClient
{
    // Giới hạn độ dài theo cột CSDL (Title, ChannelTitle 255; ThumbnailUrl 500).
    private const int MaxTitle = 255, MaxThumbnail = 500;

    private record OEmbedJson(
        [property: JsonPropertyName("title")] string? Title,
        [property: JsonPropertyName("author_name")] string? AuthorName,
        [property: JsonPropertyName("thumbnail_url")] string? ThumbnailUrl);

    public async Task<OEmbedResult> GetAsync(string videoId, CancellationToken ct = default)
    {
        // Luôn dựng lại link chuẩn từ mã video đã kiểm tra, không chuyển link gốc của người dùng sang YouTube.
        var url = $"oembed?format=json&url={Uri.EscapeDataString($"https://www.youtube.com/watch?v={videoId}")}";
        try
        {
            using var response = await http.GetAsync(url, ct);
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<OEmbedJson>(ct);
                if (data?.Title is null) return new OEmbedResult(OEmbedStatus.Unavailable);
                return new OEmbedResult(OEmbedStatus.Found,
                    Cut(data.Title, MaxTitle),
                    Cut(data.AuthorName ?? "", MaxTitle),
                    // Phòng khi oEmbed thiếu ảnh: dùng ảnh mặc định của YouTube theo mã video.
                    Cut(data.ThumbnailUrl ?? $"https://i.ytimg.com/vi/{videoId}/hqdefault.jpg", MaxThumbnail));
            }

            // YouTube trả 400/404 (không có video), 401/403 (riêng tư hoặc không cho nhúng).
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound
                or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                return new OEmbedResult(OEmbedStatus.NotPlayable);

            logger.LogWarning("oEmbed trả mã {Status} cho video {VideoId}", (int)response.StatusCode, videoId);
            return new OEmbedResult(OEmbedStatus.Unavailable);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Không gọi được oEmbed cho video {VideoId}", videoId);
            return new OEmbedResult(OEmbedStatus.Unavailable);
        }
    }

    private static string Cut(string s, int max) => s.Length <= max ? s : s[..max];
}
