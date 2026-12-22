using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;

namespace SafeEyes.Api.Services;

/// <summary>
/// Tách mã video (11 ký tự) từ link YouTube mà phụ huynh dán hoặc chia sẻ (UC2.1, BR2.3, AC1).
/// Chỉ nhận video lẻ: youtube.com/watch?v=…, youtu.be/…, youtube.com/shorts/….
/// Link kênh, playlist, hay trang khác → không nhận (trả false).
/// </summary>
public static partial class YoutubeUrlParser
{
    // Mã video YouTube: đúng 11 ký tự gồm chữ, số, '-' và '_'.
    [GeneratedRegex("^[A-Za-z0-9_-]{11}$")]
    private static partial Regex VideoIdPattern();

    private static readonly HashSet<string> YoutubeHosts =
        ["youtube.com", "www.youtube.com", "m.youtube.com"];

    public static bool TryGetVideoId(string? input, out string videoId)
    {
        videoId = "";
        if (string.IsNullOrWhiteSpace(input)) return false;

        var text = input.Trim();
        // Phụ huynh có thể dán thiếu "https://", ví dụ "youtu.be/M7lc1UVf-VE".
        if (!text.Contains("://")) text = "https://" + text;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) return false;

        var host = uri.Host.ToLowerInvariant();
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        string? candidate = null;

        if (host == "youtu.be" && segments.Length >= 1)
        {
            candidate = segments[0];                                   // youtu.be/<mã>?si=…
        }
        else if (YoutubeHosts.Contains(host) && segments.Length >= 1)
        {
            if (segments[0] == "watch")
            {
                // A1.2: chỉ lấy tham số v, bỏ qua &t=, &list=, &si=…
                var query = QueryHelpers.ParseQuery(uri.Query);
                if (query.TryGetValue("v", out var v)) candidate = v.ToString();
            }
            else if (segments[0] == "shorts" && segments.Length >= 2)
            {
                candidate = segments[1];                               // youtube.com/shorts/<mã>
            }
        }

        if (candidate is null || !VideoIdPattern().IsMatch(candidate)) return false;
        videoId = candidate;
        return true;
    }
}
