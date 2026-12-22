using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

/// <summary>AC1, AC2: tách đúng mã video từ các dạng link; link không hợp lệ bị từ chối.</summary>
public class YoutubeUrlParserTests
{
    private const string Id = "M7lc1UVf-VE";

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=M7lc1UVf-VE")]
    [InlineData("https://youtube.com/watch?v=M7lc1UVf-VE")]
    [InlineData("https://m.youtube.com/watch?v=M7lc1UVf-VE")]
    [InlineData("http://www.youtube.com/watch?v=M7lc1UVf-VE")]
    [InlineData("https://youtu.be/M7lc1UVf-VE")]
    [InlineData("https://www.youtube.com/shorts/M7lc1UVf-VE")]
    // A1.2: link có thêm tham số → chỉ lấy mã video.
    [InlineData("https://www.youtube.com/watch?v=M7lc1UVf-VE&t=30s")]
    [InlineData("https://www.youtube.com/watch?v=M7lc1UVf-VE&list=PL123abc&index=2")]
    [InlineData("https://www.youtube.com/watch?feature=share&v=M7lc1UVf-VE")]
    [InlineData("https://youtu.be/M7lc1UVf-VE?si=AbCdEf123")]
    [InlineData("https://youtube.com/shorts/M7lc1UVf-VE?si=AbCdEf123")]
    // Dán thiếu https://, thừa khoảng trắng.
    [InlineData("youtu.be/M7lc1UVf-VE")]
    [InlineData("  https://www.youtube.com/watch?v=M7lc1UVf-VE  ")]
    public void TryGetVideoId_AcceptsSingleVideoLinks(string url)
    {
        Assert.True(YoutubeUrlParser.TryGetVideoId(url, out var videoId));
        Assert.Equal(Id, videoId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("xin chào")]
    [InlineData("https://www.google.com/watch?v=M7lc1UVf-VE")]          // không phải YouTube
    [InlineData("https://notyoutube.com/watch?v=M7lc1UVf-VE")]
    [InlineData("https://www.youtube.com/watch?v=abc")]                 // mã sai độ dài
    [InlineData("https://www.youtube.com/watch?v=M7lc1UVf-VE1")]
    [InlineData("https://www.youtube.com/watch?v=M7lc1UVf%3CVE")]       // ký tự lạ
    [InlineData("https://www.youtube.com/watch")]                       // thiếu v
    [InlineData("https://www.youtube.com/playlist?list=PL123abc")]      // BR2.3: không nhận playlist
    [InlineData("https://www.youtube.com/@kenhthieunhi")]               // BR2.3: không nhận kênh
    [InlineData("https://www.youtube.com/")]
    [InlineData("ftp://youtu.be/M7lc1UVf-VE")]
    public void TryGetVideoId_RejectsInvalidLinks(string? url)
        => Assert.False(YoutubeUrlParser.TryGetVideoId(url, out _));
}
