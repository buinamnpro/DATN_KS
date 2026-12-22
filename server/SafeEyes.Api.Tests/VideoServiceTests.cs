using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

/// <summary>Unit test VideoService (AC11): thêm, thêm trùng, khôi phục, xóa mềm, báo video lỗi.</summary>
public class VideoServiceTests
{
    private const string Url = "https://www.youtube.com/watch?v=M7lc1UVf-VE";
    private const string VideoId = "M7lc1UVf-VE";

    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 12, 22, 8, 0, 0, TimeSpan.Zero));
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"video-{Guid.NewGuid()}").Options);
    private readonly FakeOEmbedClient _oEmbed = new();
    private readonly VideoService _service;
    private readonly int _parentA, _parentB, _an, _binh, _childOfB, _deviceOfAn;

    public VideoServiceTests()
    {
        _service = new VideoService(_db, _oEmbed, _clock);

        var a = new ParentAccount { Email = "a@gmail.com", PasswordHash = "x" };
        var b = new ParentAccount { Email = "b@gmail.com", PasswordHash = "x" };
        var an = new ChildProfile { Name = "An", BirthYear = 2019, Parent = a };
        var binh = new ChildProfile { Name = "Bình", BirthYear = 2017, Parent = a };
        var cuong = new ChildProfile { Name = "Cường", BirthYear = 2018, Parent = b };
        var device = new Device { DeviceName = "OPPO", Child = an };
        _db.AddRange(a, b, an, binh, cuong, device);
        _db.SaveChanges();
        (_parentA, _parentB, _an, _binh, _childOfB, _deviceOfAn) = (a.Id, b.Id, an.Id, binh.Id, cuong.Id, device.Id);
    }

    [Fact]
    public async Task Lookup_ValidLink_ReturnsPreview()
    {
        var result = await _service.LookupAsync(Url + "&t=30s");

        Assert.Equal(VideoStatus.Success, result.Status);
        Assert.Equal(VideoId, result.Preview!.YoutubeVideoId);
        Assert.Equal("Video M7lc1UVf-VE", result.Preview.Title);
    }

    [Fact]
    public async Task Lookup_InvalidLink_DoesNotCallYoutube()
    {
        var result = await _service.LookupAsync("https://www.google.com");

        Assert.Equal(VideoStatus.InvalidLink, result.Status);
        Assert.Equal(0, _oEmbed.Calls);
    }

    [Theory]
    [InlineData(FakeOEmbedClient.PrivateId, VideoStatus.NotPlayable)]
    [InlineData(FakeOEmbedClient.OfflineId, VideoStatus.Unavailable)]
    public async Task Lookup_YoutubeProblems_MapToStatus(string id, VideoStatus expected)
        => Assert.Equal(expected, (await _service.LookupAsync($"https://youtu.be/{id}")).Status);

    [Fact]
    public async Task Add_ForTwoChildren_SavesOneRowEach()
    {
        var result = await _service.AddAsync(_parentA, Url, [_an, _binh]);

        Assert.Equal(VideoStatus.Success, result.Status);
        Assert.All(result.Children!, c => Assert.Equal(AddOutcome.Added, c.Outcome));
        Assert.Equal(2, await _db.AllowedVideos.CountAsync());
        var saved = await _db.AllowedVideos.FirstAsync();
        Assert.Equal("Kênh Thiếu Nhi", saved.ChannelTitle);
        Assert.Equal(_clock.Now.UtcDateTime, saved.AddedAt);
    }

    [Fact]
    public async Task Add_Twice_ReportsAlreadyExists_NoDuplicate()
    {
        await _service.AddAsync(_parentA, Url, [_an]);

        // Thêm lại bằng dạng link khác của cùng video (AC5).
        var result = await _service.AddAsync(_parentA, $"https://youtu.be/{VideoId}?si=abc", [_an, _binh]);

        Assert.Equal(AddOutcome.AlreadyExists, result.Children!.Single(c => c.ChildId == _an).Outcome);
        Assert.Equal(AddOutcome.Added, result.Children!.Single(c => c.ChildId == _binh).Outcome);
        Assert.Equal(1, await _db.AllowedVideos.CountAsync(v => v.ChildId == _an));
    }

    [Fact]
    public async Task Add_SameChildListedTwice_SavesOnce()
    {
        await _service.AddAsync(_parentA, Url, [_an, _an]);
        Assert.Equal(1, await _db.AllowedVideos.CountAsync());
    }

    [Fact]
    public async Task Add_WithOtherParentsChild_RejectsWholeRequest()
    {
        var result = await _service.AddAsync(_parentA, Url, [_an, _childOfB]);

        Assert.Equal(VideoStatus.ChildNotFound, result.Status);
        Assert.Equal(0, await _db.AllowedVideos.CountAsync());
    }

    [Fact]
    public async Task Add_InvalidOrPrivateVideo_SavesNothing()
    {
        Assert.Equal(VideoStatus.InvalidLink, (await _service.AddAsync(_parentA, "abc", [_an])).Status);
        Assert.Equal(VideoStatus.NotPlayable,
            (await _service.AddAsync(_parentA, $"https://youtu.be/{FakeOEmbedClient.PrivateId}", [_an])).Status);
        Assert.Equal(0, await _db.AllowedVideos.CountAsync());
    }

    [Fact]
    public async Task List_OnlyThisChild_NewestFirst_HidesRemoved()
    {
        await _service.AddAsync(_parentA, "https://youtu.be/AAAAAAAAAAA", [_an]);
        _clock.Advance(TimeSpan.FromMinutes(1));
        await _service.AddAsync(_parentA, "https://youtu.be/BBBBBBBBBBB", [_an]);
        _clock.Advance(TimeSpan.FromMinutes(1));
        await _service.AddAsync(_parentA, "https://youtu.be/CCCCCCCCCCC", [_an]);
        await _service.AddAsync(_parentA, "https://youtu.be/DDDDDDDDDDD", [_binh]);
        var c = await _db.AllowedVideos.SingleAsync(v => v.YoutubeVideoId == "CCCCCCCCCCC");
        await _service.RemoveAsync(_parentA, _an, c.Id);

        var list = await _service.ListAsync(_parentA, _an);

        Assert.Equal(["BBBBBBBBBBB", "AAAAAAAAAAA"], list!.Select(v => v.YoutubeVideoId));
    }

    [Fact]
    public async Task List_OtherParentsChild_ReturnsNull()
        => Assert.Null(await _service.ListAsync(_parentB, _an));

    [Fact]
    public async Task Remove_IsSoftDelete_RowKeepsTitle()
    {
        var video = (await _service.AddAsync(_parentA, Url, [_an])).Children!.Single().Video;

        Assert.True(await _service.RemoveAsync(_parentA, _an, video.Id));

        var row = await _db.AllowedVideos.SingleAsync();
        Assert.Equal(_clock.Now.UtcDateTime, row.RemovedAt);
        Assert.Equal("Video M7lc1UVf-VE", row.Title);   // BR2.5: báo cáo cũ vẫn có tiêu đề
        Assert.False(await _service.RemoveAsync(_parentA, _an, video.Id)); // xóa lần 2 → không tìm thấy
    }

    [Fact]
    public async Task Remove_ByOtherParent_OrWrongChild_ReturnsFalse()
    {
        var video = (await _service.AddAsync(_parentA, Url, [_an])).Children!.Single().Video;

        Assert.False(await _service.RemoveAsync(_parentB, _an, video.Id));
        Assert.False(await _service.RemoveAsync(_parentA, _binh, video.Id));
        Assert.Null((await _db.AllowedVideos.SingleAsync()).RemovedAt);
    }

    [Fact]
    public async Task Add_AfterRemove_RestoresSameRow()
    {
        var first = (await _service.AddAsync(_parentA, Url, [_an])).Children!.Single().Video;
        await _service.MarkUnplayableAsync(_deviceOfAn, first.Id);
        await _service.RemoveAsync(_parentA, _an, first.Id);
        _clock.Advance(TimeSpan.FromDays(1));

        var result = await _service.AddAsync(_parentA, Url, [_an]);

        var restored = result.Children!.Single();
        Assert.Equal(AddOutcome.Restored, restored.Outcome);
        Assert.Equal(first.Id, restored.Video.Id);                       // Q2-6: cùng dòng cũ
        Assert.Null(restored.Video.RemovedAt);
        Assert.Null(restored.Video.UnplayableAt);
        Assert.Equal(_clock.Now.UtcDateTime, restored.Video.AddedAt);     // lên đầu danh sách
        Assert.Equal(1, await _db.AllowedVideos.CountAsync());
    }

    [Fact]
    public async Task MarkUnplayable_ByOwnDevice_SetsFlagOnce()
    {
        var video = (await _service.AddAsync(_parentA, Url, [_an])).Children!.Single().Video;
        var firstReport = _clock.Now.UtcDateTime;

        Assert.True(await _service.MarkUnplayableAsync(_deviceOfAn, video.Id));
        _clock.Advance(TimeSpan.FromMinutes(5));
        Assert.True(await _service.MarkUnplayableAsync(_deviceOfAn, video.Id));

        Assert.Equal(firstReport, (await _db.AllowedVideos.SingleAsync()).UnplayableAt);
    }

    [Fact]
    public async Task MarkUnplayable_VideoOfOtherChild_ReturnsFalse()
    {
        var video = (await _service.AddAsync(_parentA, Url, [_binh])).Children!.Single().Video;

        Assert.False(await _service.MarkUnplayableAsync(_deviceOfAn, video.Id));
        Assert.Null((await _db.AllowedVideos.SingleAsync()).UnplayableAt);
    }
}
