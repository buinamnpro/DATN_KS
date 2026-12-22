using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

/// <summary>
/// YouTube giả cho test: không gọi mạng thật, kết quả luôn như nhau.
/// Mã "PrivateVid1" → video riêng tư; "OfflineVid1" → mất mạng; mã khác → video bình thường.
/// </summary>
public class FakeOEmbedClient : IYoutubeOEmbedClient
{
    public const string PrivateId = "PrivateVid1";
    public const string OfflineId = "OfflineVid1";

    public int Calls { get; private set; }

    public Task<OEmbedResult> GetAsync(string videoId, CancellationToken ct = default)
    {
        Calls++;
        return Task.FromResult(videoId switch
        {
            PrivateId => new OEmbedResult(OEmbedStatus.NotPlayable),
            OfflineId => new OEmbedResult(OEmbedStatus.Unavailable),
            _ => new OEmbedResult(OEmbedStatus.Found, $"Video {videoId}", "Kênh Thiếu Nhi",
                $"https://i.ytimg.com/vi/{videoId}/hqdefault.jpg"),
        });
    }
}
