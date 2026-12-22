using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

/// <summary>Unit test lưu phiên xem (UC3.6): đủ cảnh báo, gửi lại không trùng, chặn số liệu vô lý.</summary>
public class SessionServiceTests
{
    private static readonly DateTime Start = new(2026, 12, 22, 8, 0, 0, DateTimeKind.Utc);

    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"session-{Guid.NewGuid()}").Options);
    private readonly SessionService _service;
    private readonly int _deviceOfAn, _deviceOfBinh, _videoOfAn, _videoOfBinh;

    public SessionServiceTests()
    {
        _service = new SessionService(_db);
        var a = new ParentAccount { Email = "a@gmail.com", PasswordHash = "x" };
        var an = new ChildProfile { Name = "An", BirthYear = 2019, Parent = a };
        var binh = new ChildProfile { Name = "Bình", BirthYear = 2017, Parent = a };
        var d1 = new Device { DeviceName = "OPPO", Child = an };
        var d2 = new Device { DeviceName = "Samsung", Child = binh };
        var v1 = Video(an, "AAAAAAAAAAA");
        var v2 = Video(binh, "BBBBBBBBBBB");
        _db.AddRange(a, an, binh, d1, d2, v1, v2);
        _db.SaveChanges();
        (_deviceOfAn, _deviceOfBinh, _videoOfAn, _videoOfBinh) = (d1.Id, d2.Id, v1.Id, v2.Id);
    }

    private static AllowedVideo Video(ChildProfile c, string id)
        => new() { Child = c, YoutubeVideoId = id, Title = "T", ChannelTitle = "K", ThumbnailUrl = "u" };

    private SessionInput Input(Guid? id = null, int? videoId = null, int watched = 540,
        TimeSpan? length = null, params AlertInput[] alerts)
        => new(id ?? Guid.NewGuid(), videoId ?? _videoOfAn, Start, Start + (length ?? TimeSpan.FromMinutes(10)),
            watched, 38.46m, alerts);

    [Fact]
    public async Task Save_StoresSessionWithAlerts()
    {
        var result = await _service.SaveAsync(_deviceOfAn, Input(alerts:
        [
            new AlertInput(AlertType.TooClose, Start.AddMinutes(2), 24.37m, 12),
            new AlertInput(AlertType.NoFace, Start.AddMinutes(5), null, 7),
        ]));

        Assert.Equal(SessionStatus.Created, result.Status);
        var saved = await _db.WatchSessions.Include(s => s.Alerts).SingleAsync();
        Assert.Equal(_deviceOfAn, saved.DeviceId);
        Assert.Equal(540, saved.WatchedSeconds);
        Assert.Equal(38.5m, saved.AvgDistanceCm);                       // làm tròn 1 chữ số
        Assert.Equal(2, saved.Alerts.Count);
        var tooClose = saved.Alerts.Single(a => a.Type == AlertType.TooClose);
        Assert.Equal(24.4m, tooClose.DistanceCm);
        Assert.Equal(12, tooClose.DurationSeconds);
    }

    [Fact]
    public async Task Save_SameClientSessionIdTwice_NoDuplicate()   // E6.1: gửi lại sau khi mất mạng
    {
        var id = Guid.NewGuid();
        var alert = new AlertInput(AlertType.TooClose, Start.AddMinutes(1), 25m, 5);
        var first = await _service.SaveAsync(_deviceOfAn, Input(id, alerts: alert));

        var again = await _service.SaveAsync(_deviceOfAn, Input(id, alerts: alert));

        Assert.Equal(SessionStatus.AlreadySaved, again.Status);
        Assert.Equal(first.Session!.Id, again.Session!.Id);
        Assert.Equal(1, await _db.WatchSessions.CountAsync());
        Assert.Equal(1, await _db.AlertEvents.CountAsync());
    }

    [Fact]
    public async Task Save_ClientSessionIdOfOtherChild_IsConflict()
    {
        var id = Guid.NewGuid();
        await _service.SaveAsync(_deviceOfAn, Input(id));

        var result = await _service.SaveAsync(_deviceOfBinh, Input(id, _videoOfBinh));

        Assert.Equal(SessionStatus.Conflict, result.Status);
    }

    [Fact]
    public async Task Save_VideoOfOtherChild_IsRejected()
    {
        var result = await _service.SaveAsync(_deviceOfAn, Input(videoId: _videoOfBinh));

        Assert.Equal(SessionStatus.VideoNotFound, result.Status);
        Assert.Equal(0, await _db.WatchSessions.CountAsync());
    }

    [Fact]
    public async Task Save_RemovedVideo_StillAccepted()   // A3.2: video bị xóa khi trẻ đang xem
    {
        var video = await _db.AllowedVideos.FindAsync(_videoOfAn);
        video!.RemovedAt = Start;
        await _db.SaveChangesAsync();

        Assert.Equal(SessionStatus.Created, (await _service.SaveAsync(_deviceOfAn, Input())).Status);
    }

    [Fact]
    public async Task Save_NonTooCloseAlert_DropsDistance()
    {
        await _service.SaveAsync(_deviceOfAn, Input(alerts: new AlertInput(AlertType.NoFace, Start.AddMinutes(1), 40m, 6)));
        Assert.Null((await _db.AlertEvents.SingleAsync()).DistanceCm);
    }

    public static TheoryData<string> InvalidCases => ["endBeforeStart", "watchedTooLong", "tooLongSession", "alertOutside", "tooCloseNoDistance"];

    [Theory]
    [MemberData(nameof(InvalidCases))]
    public async Task Save_InvalidNumbers_AreRejected(string kind)
    {
        var input = kind switch
        {
            "endBeforeStart" => Input(length: TimeSpan.FromMinutes(-1), watched: 0),
            "watchedTooLong" => Input(watched: 606),                          // phiên 600 giây
            "tooLongSession" => Input(length: TimeSpan.FromDays(2)),
            "alertOutside" => Input(alerts: new AlertInput(AlertType.NoFace, Start.AddHours(1), null, 5)),
            _ => Input(alerts: new AlertInput(AlertType.TooClose, Start.AddMinutes(1), null, 5)),
        };

        var result = await _service.SaveAsync(_deviceOfAn, input);

        Assert.Equal(SessionStatus.Invalid, result.Status);
        Assert.NotNull(result.Error);
        Assert.Equal(0, await _db.WatchSessions.CountAsync());
    }

    [Fact]
    public async Task Save_WatchedSlightlyOverLength_Tolerated()   // sai số đồng hồ ≤ 5 giây
        => Assert.Equal(SessionStatus.Created, (await _service.SaveAsync(_deviceOfAn, Input(watched: 604))).Status);
}
