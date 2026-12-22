using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

/// <summary>UC5 – service tổng hợp báo cáo (AC3, AC4, AC6 phần service, AC7, AC9).</summary>
public class ReportServiceTests
{
    private static readonly TimeSpan Vn = TimeSpan.FromHours(7);
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"report-{Guid.NewGuid()}").Options);
    private readonly ReportService _service;
    private readonly ParentAccount _parent, _other;
    private readonly ChildProfile _an, _binh;
    private readonly AllowedVideo _cartoon, _song;

    // Thứ Hai 21/12/2026 … Chủ nhật 27/12/2026.
    private static readonly DateOnly Mon = new(2026, 12, 21), Tue = new(2026, 12, 22), Sun = new(2026, 12, 27);

    public ReportServiceTests()
    {
        _service = new ReportService(_db);
        _parent = new ParentAccount { Email = "a@gmail.com", PasswordHash = "x" };
        _other = new ParentAccount { Email = "b@gmail.com", PasswordHash = "x" };
        _an = new ChildProfile { Name = "An", BirthYear = 2019, Parent = _parent, WeekdayLimitMinutes = 45, WeekendLimitMinutes = 120 };
        _binh = new ChildProfile { Name = "Bình", BirthYear = 2017, Parent = _parent };
        _cartoon = new AllowedVideo { Child = _an, YoutubeVideoId = "AAAAAAAAAAA", Title = "Hoạt hình", ChannelTitle = "K", ThumbnailUrl = "u1" };
        _song = new AllowedVideo { Child = _an, YoutubeVideoId = "BBBBBBBBBBB", Title = "Bài hát", ChannelTitle = "K", ThumbnailUrl = "u2" };
        _db.AddRange(_parent, _other, _an, _binh, _cartoon, _song);
        _db.SaveChanges();
    }

    private static DateTimeOffset VnTime(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, Vn);

    private WatchSession AddSession(DateTimeOffset start, int watched, decimal? distance = null,
        AllowedVideo? video = null, ChildProfile? child = null, params AlertEvent[] alerts)
    {
        var session = new WatchSession
        {
            ClientSessionId = Guid.NewGuid(), Child = child ?? _an, AllowedVideo = video ?? _cartoon,
            StartAt = start.UtcDateTime, EndAt = start.UtcDateTime.AddSeconds(watched + 60),
            WatchedSeconds = watched, AvgDistanceCm = distance, Alerts = [.. alerts],
        };
        _db.WatchSessions.Add(session);
        _db.SaveChanges();
        return session;
    }

    private static AlertEvent Alert(AlertType type, DateTimeOffset at, decimal? distance = null, int? duration = null)
        => new() { Type = type, OccurredAt = at.UtcDateTime, DistanceCm = distance, DurationSeconds = duration };

    [Fact]
    public void WeightedAverage_WeightsByWatchTime()   // AC3, BR5.3
    {
        // 40 phút ở 40 cm + 5 phút ở 20 cm → (40×2400 + 20×300) / 2700 = 37,8 cm (không phải 30 cm).
        Assert.Equal(37.8m, ReportService.WeightedAverage([(40m, 2400), (20m, 300)]));
        // Phiên không đo được (null) hoặc 0 giây bị bỏ qua.
        Assert.Equal(40m, ReportService.WeightedAverage([(40m, 600), (null, 900), (10m, 0)]));
        Assert.Null(ReportService.WeightedAverage([(null, 600)]));
    }

    [Fact]
    public async Task Daily_DistanceIsWeighted()   // AC3 qua service
    {
        AddSession(VnTime(22, 9), 2400, 40m);
        AddSession(VnTime(22, 15), 300, 20m);

        var report = await _service.GetDailyAsync(_parent.Id, _an.Id, Tue, Tue);

        Assert.Equal(37.8m, report!.Days.Single().AvgDistanceCm);
        Assert.Equal(37.8m, report.Summary.AvgDistanceCm);
    }

    [Fact]
    public async Task Daily_SessionsAt2350And0010_GoToDifferentDays()   // AC4, BR5.1
    {
        AddSession(VnTime(21, 23, 50), 300);
        AddSession(VnTime(22, 0, 10), 600);

        var report = await _service.GetDailyAsync(_parent.Id, _an.Id, Mon, Tue);

        Assert.Equal([300, 600], report!.Days.Select(d => d.WatchedSeconds));
    }

    [Fact]
    public async Task Daily_Week_HasAll7Days_ZeroWhenNotWatched_AndWeekendLimit()   // AC5 phần server
    {
        AddSession(VnTime(23, 10), 900);

        var report = await _service.GetDailyAsync(_parent.Id, _an.Id, Mon, Sun);

        Assert.Equal(7, report!.Days.Count);
        Assert.Equal([0, 0, 900, 0, 0, 0, 0], report.Days.Select(d => d.WatchedSeconds));
        Assert.Equal([45, 45, 45, 45, 45, 120, 120], report.Days.Select(d => d.LimitMinutes));
        Assert.Null(report.Days[0].AvgDistanceCm);
        Assert.Equal(900, report.Summary.TotalWatchedSeconds);
        Assert.Equal(900 / 7, report.Summary.AvgWatchedSecondsPerDay);
    }

    [Fact]
    public async Task Daily_CountsAlertsExtensionsAndOverLimit()   // AC2 phần server
    {
        AddSession(VnTime(22, 9), 2700, 35m, alerts:
        [
            Alert(AlertType.TooClose, VnTime(22, 9, 5), 22.4m, 12),
            Alert(AlertType.TooClose, VnTime(22, 9, 10), 24m, 8),
            Alert(AlertType.NoFace, VnTime(22, 9, 15), duration: 30),
            Alert(AlertType.Break, VnTime(22, 9, 20), duration: 20),
        ]);
        AddSession(VnTime(22, 10), 900, 33m, alerts: [Alert(AlertType.TimeLimit, VnTime(22, 10, 15))]);
        _db.TimeExtensions.AddRange(
            new TimeExtension { Child = _an, Date = Tue, Minutes = 15, CreatedAt = VnTime(22, 9, 50).UtcDateTime },
            new TimeExtension { Child = _an, Date = Mon, Minutes = 30, CreatedAt = VnTime(21, 9).UtcDateTime });
        _db.SaveChanges();

        var day = (await _service.GetDailyAsync(_parent.Id, _an.Id, Tue, Tue))!.Days.Single();

        Assert.Equal((2, 20, 1, 1, true), (day.TooCloseCount, day.TooClosePausedSeconds, day.NoFaceCount, day.BreakCount, day.TimeLimitReached));
        Assert.Equal(15, day.ExtensionMinutes);   // phần cho thêm của hôm qua không tính
        Assert.Equal(2, day.SessionCount);
        // 3600 giây > giới hạn 45 phút → 1 ngày vượt giới hạn.
        var week = await _service.GetDailyAsync(_parent.Id, _an.Id, Mon, Sun);
        Assert.Equal(1, week!.Summary.DaysOverLimit);
        Assert.Equal(2, week.Summary.TooCloseCount);
    }

    [Fact]
    public async Task Daily_IgnoresOtherChild()
    {
        AddSession(VnTime(22, 9), 600, child: _binh, video: new AllowedVideo
            { Child = _binh, YoutubeVideoId = "CCCCCCCCCCC", Title = "X", ChannelTitle = "K", ThumbnailUrl = "u" });

        var report = await _service.GetDailyAsync(_parent.Id, _an.Id, Tue, Tue);

        Assert.Equal(0, report!.Days.Single().WatchedSeconds);
    }

    [Fact]
    public async Task OtherParent_GetsNull()   // AC7, BR5.6
    {
        Assert.Null(await _service.GetDailyAsync(_other.Id, _an.Id, Tue, Tue));
        Assert.Null(await _service.GetVideosAsync(_other.Id, _an.Id, Tue));
        Assert.Null(await _service.GetAlertsAsync(_other.Id, _an.Id, Tue, Tue, null));
    }

    [Fact]
    public async Task Videos_GroupedPerVideo_RemovedVideoKeepsTitle()   // AC6, BR5.4
    {
        AddSession(VnTime(22, 9), 600, 40m, _cartoon);
        AddSession(VnTime(22, 11), 1200, 30m, _cartoon);
        AddSession(VnTime(22, 14), 300, 25m, _song);
        AddSession(VnTime(21, 14), 999, 25m, _song);   // hôm qua → không tính
        _song.RemovedAt = DateTime.UtcNow;
        _db.SaveChanges();

        var videos = await _service.GetVideosAsync(_parent.Id, _an.Id, Tue);

        Assert.Equal(2, videos!.Count);
        Assert.Equal(("Hoạt hình", 1800, 33.3m, 2, false),
            (videos[0].Title, videos[0].WatchedSeconds, videos[0].AvgDistanceCm, videos[0].SessionCount, videos[0].IsRemoved));
        Assert.Equal(("Bài hát", 300, true), (videos[1].Title, videos[1].WatchedSeconds, videos[1].IsRemoved));
    }

    [Fact]
    public async Task Alerts_NewestFirst_IncludesExtensions_AndFilters()   // UC5.3
    {
        AddSession(VnTime(22, 9), 1800, 35m, _song, alerts:
        [
            Alert(AlertType.TooClose, VnTime(22, 9, 5), 22.4m, 12),
            Alert(AlertType.Break, VnTime(22, 9, 20), duration: 20),
        ]);
        AddSession(VnTime(21, 9), 600, alerts: [Alert(AlertType.NoFace, VnTime(21, 9, 2), duration: 5)]);
        _db.TimeExtensions.Add(new TimeExtension { Child = _an, Date = Tue, Minutes = 30, CreatedAt = VnTime(22, 10).UtcDateTime });
        _db.SaveChanges();

        var all = await _service.GetAlertsAsync(_parent.Id, _an.Id, Tue, Tue, null);
        Assert.Equal([ReportAlertType.Extension, ReportAlertType.Break, ReportAlertType.TooClose], all!.Select(a => a.Type));
        Assert.Equal(30, all[0].Minutes);
        Assert.Equal((22.4m, 12, "Bài hát"), (all[2].DistanceCm, all[2].DurationSeconds, all[2].VideoTitle));

        var tooClose = await _service.GetAlertsAsync(_parent.Id, _an.Id, Tue, Tue, ReportAlertType.TooClose);
        Assert.Single(tooClose!);
        var extensions = await _service.GetAlertsAsync(_parent.Id, _an.Id, Tue, Tue, ReportAlertType.Extension);
        Assert.Single(extensions!);
        var twoDays = await _service.GetAlertsAsync(_parent.Id, _an.Id, Mon, Tue, null);
        Assert.Equal(4, twoDays!.Count);
    }
}
