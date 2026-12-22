using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

/// <summary>Thời gian xem hôm nay (AC7, AC8, AC11, AC12) và cho thêm giờ (AC10 phần server).</summary>
public class WatchTimeServiceTests
{
    private static readonly TimeSpan Vn = TimeSpan.FromHours(7);
    // Thứ Ba 22/12/2026, 15:00 giờ Việt Nam.
    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 12, 22, 15, 0, 0, Vn));
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"watch-{Guid.NewGuid()}").Options);
    private readonly WatchTimeService _service;
    private readonly ChildProfile _an, _binh;
    private readonly Device _phone, _tablet;
    private readonly AllowedVideo _video;

    public WatchTimeServiceTests()
    {
        _service = new WatchTimeService(_db, _clock);
        var a = new ParentAccount { Email = "a@gmail.com", PasswordHash = "x" };
        _an = new ChildProfile { Name = "An", BirthYear = 2019, Parent = a, WeekdayLimitMinutes = 45, WeekendLimitMinutes = 120 };
        _binh = new ChildProfile { Name = "Bình", BirthYear = 2017, Parent = a };
        _phone = new Device { DeviceName = "OPPO", Child = _an };
        _tablet = new Device { DeviceName = "Tab", Child = _an };
        _video = new AllowedVideo { Child = _an, YoutubeVideoId = "AAAAAAAAAAA", Title = "T", ChannelTitle = "K", ThumbnailUrl = "u" };
        _db.AddRange(a, _an, _binh, _phone, _tablet, _video);
        _db.SaveChanges();
    }

    private void AddSession(ChildProfile child, Device? device, DateTimeOffset start, int watched)
    {
        _db.WatchSessions.Add(new WatchSession
        {
            ClientSessionId = Guid.NewGuid(), Child = child, Device = device, AllowedVideo = _video,
            StartAt = start.UtcDateTime, EndAt = start.UtcDateTime.AddSeconds(watched + 30), WatchedSeconds = watched,
        });
        _db.SaveChanges();
    }

    private static DateTimeOffset VnTime(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, Vn);

    [Fact]
    public async Task Today_SumsAllDevices()   // BR4.4, AC8: xem 10 phút máy 1 → máy 2 biết
    {
        AddSession(_an, _phone, VnTime(22, 9), 600);
        AddSession(_an, _tablet, VnTime(22, 14), 300);

        var today = await _service.GetTodayAsync(_an);

        Assert.Equal(new DateOnly(2026, 12, 22), today.Date);
        Assert.Equal(900, today.WatchedSeconds);
    }

    [Fact]
    public async Task Today_UsesVietnamMidnight()   // AC11: qua 0 giờ → về 0
    {
        AddSession(_an, _phone, VnTime(21, 23, 50), 500);    // 23:50 hôm qua (= 16:50 UTC hôm qua)
        AddSession(_an, _phone, VnTime(22, 0, 5), 120);      // 00:05 hôm nay (= 17:05 UTC hôm qua!)

        Assert.Equal(120, (await _service.GetTodayAsync(_an)).WatchedSeconds);
    }

    [Fact]
    public async Task Today_IgnoresOtherChild()
    {
        AddSession(_binh, null, VnTime(22, 9), 600);
        Assert.Equal(0, (await _service.GetTodayAsync(_an)).WatchedSeconds);
    }

    [Fact]
    public async Task Today_WeekdayVsWeekendLimit()   // AC7
    {
        Assert.Equal(45, (await _service.GetTodayAsync(_an)).LimitMinutes);   // thứ Ba

        _clock.Advance(TimeSpan.FromDays(4));                                  // thứ Bảy 26/12
        Assert.Equal(120, (await _service.GetTodayAsync(_an)).LimitMinutes);
        _clock.Advance(TimeSpan.FromDays(1));                                  // chủ nhật
        Assert.Equal(120, (await _service.GetTodayAsync(_an)).LimitMinutes);
        _clock.Advance(TimeSpan.FromDays(1));                                  // thứ Hai
        Assert.Equal(45, (await _service.GetTodayAsync(_an)).LimitMinutes);
    }

    [Fact]
    public async Task Extension_CountsOnlyToday()   // BR4.6
    {
        await _service.AddExtensionAsync(_phone.Id, 15, VnTime(22, 14));
        await _service.AddExtensionAsync(_tablet.Id, 30, VnTime(22, 14, 30));
        Assert.Equal(45, (await _service.GetTodayAsync(_an)).ExtensionMinutes);

        _clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(0, (await _service.GetTodayAsync(_an)).ExtensionMinutes);
    }

    [Fact]
    public async Task Extension_ResendSameGrant_NotCountedTwice()   // E4.2
    {
        var first = await _service.AddExtensionAsync(_phone.Id, 15, VnTime(22, 14));
        var again = await _service.AddExtensionAsync(_phone.Id, 15, VnTime(22, 14));

        Assert.Equal(ExtensionStatus.Created, first.Status);
        Assert.Equal(ExtensionStatus.AlreadySaved, again.Status);
        Assert.Equal(15, (await _service.GetTodayAsync(_an)).ExtensionMinutes);
    }

    [Fact]
    public async Task Extension_SentLateAfterMidnight_KeepsItsOwnDay()
    {
        _clock.Advance(TimeSpan.FromHours(10));   // server nhận lúc 01:00 ngày 23
        var result = await _service.AddExtensionAsync(_phone.Id, 30, VnTime(22, 23, 40));

        Assert.Equal(new DateOnly(2026, 12, 22), result.Extension!.Date);
        Assert.Equal(0, (await _service.GetTodayAsync(_an)).ExtensionMinutes);
    }

    [Theory]
    [InlineData(20, 0)]          // số phút không cho phép
    [InlineData(15, 60)]         // thời điểm ở tương lai quá 5 phút
    [InlineData(15, -60 * 24 * 8)] // gửi muộn quá 7 ngày
    public async Task Extension_Invalid_Rejected(int minutes, int offsetMinutes)
    {
        var result = await _service.AddExtensionAsync(_phone.Id, minutes, _clock.Now.AddMinutes(offsetMinutes));

        Assert.Equal(ExtensionStatus.Invalid, result.Status);
        Assert.Equal(0, await _db.TimeExtensions.CountAsync());
    }
}
