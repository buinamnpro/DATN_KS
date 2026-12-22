using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;

namespace SafeEyes.Api.Services;

/// <summary>Thời gian xem hôm nay của một trẻ, tính chung mọi máy (BR4.4).</summary>
public record TodayUsage(DateOnly Date, int LimitMinutes, int WatchedSeconds, int ExtensionMinutes);

public enum ExtensionStatus { Created, AlreadySaved, Invalid }

public record ExtensionResult(ExtensionStatus Status, TimeExtension? Extension = null, string? Error = null);

public interface IWatchTimeService
{
    /// <summary>UC4.3 bước 1: "hôm nay" theo giờ Việt Nam – giới hạn, số giây đã xem, số phút cho thêm.</summary>
    Task<TodayUsage> GetTodayAsync(ChildProfile child, CancellationToken ct = default);

    /// <summary>UC4.4: ghi một lần phụ huynh cho thêm giờ trên máy trẻ.</summary>
    Task<ExtensionResult> AddExtensionAsync(int deviceId, int minutes, DateTimeOffset grantedAt, CancellationToken ct = default);
}

public class WatchTimeService(AppDbContext db, TimeProvider clock) : IWatchTimeService
{
    public static readonly int[] AllowedMinutes = [15, 30, 60];
    /// <summary>Đồng hồ máy trẻ được phép chạy nhanh hơn server tối đa 5 phút.</summary>
    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(5);
    /// <summary>Lần cho thêm gửi muộn quá 7 ngày (hoặc thiếu thời điểm) coi là sai.</summary>
    private static readonly TimeSpan MaxDelay = TimeSpan.FromDays(7);

    public async Task<TodayUsage> GetTodayAsync(ChildProfile child, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(VietnamTime.Now(clock).DateTime);
        // 0 giờ hôm nay ở Việt Nam = 17 giờ hôm qua theo UTC (CSDL lưu UTC).
        var startUtc = DateTime.SpecifyKind(today.ToDateTime(TimeOnly.MinValue) - VietnamTime.Offset, DateTimeKind.Utc);
        var endUtc = startUtc.AddDays(1);

        // Phiên tính vào ngày nó BẮT ĐẦU (phiên vắt qua 0 giờ tính cho hôm trước).
        var watched = await db.WatchSessions
            .Where(s => s.ChildId == child.Id && s.StartAt >= startUtc && s.StartAt < endUtc)
            .SumAsync(s => s.WatchedSeconds, ct);
        // BR4.6: chỉ cộng phần cho thêm của đúng hôm nay.
        var extra = await db.TimeExtensions
            .Where(e => e.ChildId == child.Id && e.Date == today)
            .SumAsync(e => e.Minutes, ct);

        // Thứ 7, chủ nhật dùng giới hạn cuối tuần (8a, BR4.2).
        var weekend = today.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        return new TodayUsage(today, weekend ? child.WeekendLimitMinutes : child.WeekdayLimitMinutes, watched, extra);
    }

    public async Task<ExtensionResult> AddExtensionAsync(int deviceId, int minutes, DateTimeOffset grantedAt, CancellationToken ct = default)
    {
        if (!AllowedMinutes.Contains(minutes))
            return new ExtensionResult(ExtensionStatus.Invalid, Error: "Chỉ cho thêm 15, 30 hoặc 60 phút");
        var now = clock.GetUtcNow().UtcDateTime;
        if (grantedAt.UtcDateTime > now + ClockSkew || grantedAt.UtcDateTime < now - MaxDelay)
            return new ExtensionResult(ExtensionStatus.Invalid, Error: "Thời điểm cho thêm giờ không hợp lệ");

        var childId = await db.Devices.Where(d => d.Id == deviceId).Select(d => d.ChildId).SingleAsync(ct);
        var at = grantedAt.UtcDateTime;
        at = at.AddTicks(-(at.Ticks % TimeSpan.TicksPerSecond));

        // E4.2: mất mạng thì app gửi lại. Cùng trẻ + cùng giây + cùng số phút = một lần cho thêm, không cộng hai lần.
        var existing = await db.TimeExtensions
            .SingleOrDefaultAsync(e => e.ChildId == childId && e.CreatedAt == at && e.Minutes == minutes, ct);
        if (existing is not null) return new ExtensionResult(ExtensionStatus.AlreadySaved, existing);

        var extension = new TimeExtension
        {
            ChildId = childId,
            // Ngày áp dụng = ngày (giờ Việt Nam) lúc phụ huynh bấm, không phải lúc server nhận.
            Date = DateOnly.FromDateTime(grantedAt.ToOffset(VietnamTime.Offset).DateTime),
            Minutes = minutes,
            CreatedAt = at,
        };
        db.TimeExtensions.Add(extension);
        await db.SaveChangesAsync(ct);
        return new ExtensionResult(ExtensionStatus.Created, extension);
    }
}
