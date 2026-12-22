using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;

namespace SafeEyes.Api.Services;

/// <summary>Số liệu một ngày (giờ Việt Nam) của một trẻ – UC5.1, một cột của biểu đồ tuần UC5.2.</summary>
public record DayReport(
    DateOnly Date,
    int LimitMinutes,
    int ExtensionMinutes,
    int WatchedSeconds,
    decimal? AvgDistanceCm,
    int TooCloseCount,
    int TooClosePausedSeconds,
    int NoFaceCount,
    int BreakCount,
    bool TimeLimitReached,
    int SessionCount);

/// <summary>Tổng kết cả khoảng ngày (dùng cho tổng kết tuần UC5.2).</summary>
public record ReportSummary(
    int TotalWatchedSeconds,
    int AvgWatchedSecondsPerDay,
    decimal? AvgDistanceCm,
    int TooCloseCount,
    int DaysOverLimit);

public record ReportResult(int DistanceThresholdCm, List<DayReport> Days, ReportSummary Summary);

/// <summary>Một video trong báo cáo ngày (gộp mọi phiên xem video đó trong ngày).</summary>
public record VideoReport(int AllowedVideoId, string YoutubeVideoId, string Title, string ThumbnailUrl,
    bool IsRemoved, int WatchedSeconds, decimal? AvgDistanceCm, int SessionCount);

/// <summary>Loại dòng trong danh sách cảnh báo UC5.3: 4 loại AlertEvent + "cho thêm giờ" (bảng TimeExtension).</summary>
public enum ReportAlertType { TooClose, NoFace, Break, TimeLimit, Extension }

public record AlertReport(DateTime OccurredAt, ReportAlertType Type, decimal? DistanceCm, int? DurationSeconds,
    int? Minutes, string? VideoTitle);

public interface IReportService
{
    /// <summary>Số liệu theo từng ngày trong [from, to] (gồm cả hai đầu). Null nếu không phải con của phụ huynh này.</summary>
    Task<ReportResult?> GetDailyAsync(int parentId, int childId, DateOnly from, DateOnly to, CancellationToken ct = default);

    /// <summary>Video đã xem trong một ngày, xem lâu nhất ở trên.</summary>
    Task<List<VideoReport>?> GetVideosAsync(int parentId, int childId, DateOnly date, CancellationToken ct = default);

    /// <summary>Danh sách cảnh báo trong [from, to], mới nhất ở trên, lọc theo loại nếu có.</summary>
    Task<List<AlertReport>?> GetAlertsAsync(int parentId, int childId, DateOnly from, DateOnly to,
        ReportAlertType? type, CancellationToken ct = default);
}

/// <summary>
/// UC5 – Báo cáo. KHÔNG có bảng tổng hợp: mỗi lần xem thì đọc phiên/cảnh báo rồi cộng lại (dữ liệu nhỏ, luôn đúng
/// với dữ liệu mới nhất – BR5.7). Truy vấn lấy dòng thô theo khoảng thời gian (có chỉ mục ChildId+StartAt),
/// còn việc chia theo ngày làm trong C# cho dễ đọc, dễ test và không phụ thuộc hàm ngày giờ của MySQL.
/// </summary>
public class ReportService(AppDbContext db) : IReportService
{
    /// <summary>Khoảng tối đa một lần hỏi: đủ cho báo cáo tuần/tháng, chặn truy vấn quá lớn.</summary>
    public const int MaxRangeDays = 31;

    public async Task<ReportResult?> GetDailyAsync(int parentId, int childId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var child = await FindChildAsync(parentId, childId, ct);
        if (child is null) return null;
        var (fromUtc, toUtc) = UtcRange(from, to);

        var sessions = await db.WatchSessions.AsNoTracking()
            .Where(s => s.ChildId == childId && s.StartAt >= fromUtc && s.StartAt < toUtc)
            .Select(s => new { s.StartAt, s.WatchedSeconds, s.AvgDistanceCm })
            .ToListAsync(ct);
        var alerts = await db.AlertEvents.AsNoTracking()
            .Where(a => a.Session.ChildId == childId && a.OccurredAt >= fromUtc && a.OccurredAt < toUtc)
            .Select(a => new { a.OccurredAt, a.Type, a.DurationSeconds })
            .ToListAsync(ct);
        var extensions = await db.TimeExtensions.AsNoTracking()
            .Where(e => e.ChildId == childId && e.Date >= from && e.Date <= to)
            .Select(e => new { e.Date, e.Minutes })
            .ToListAsync(ct);

        var days = new List<DayReport>();
        // Đi qua TỪNG ngày, kể cả ngày không xem (= 0) để biểu đồ tuần đủ 7 cột (AC5).
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            // AC4: phiên tính vào ngày nó BẮT ĐẦU theo giờ Việt Nam (giống cách đếm giờ ở UC4).
            var daySessions = sessions.Where(s => ToVietnamDate(s.StartAt) == day).ToList();
            // Cảnh báo tính theo ngày nó XẢY RA, để khớp với danh sách cảnh báo của ngày đó (UC5.3).
            var dayAlerts = alerts.Where(a => ToVietnamDate(a.OccurredAt) == day).ToList();
            var tooClose = dayAlerts.Where(a => a.Type == AlertType.TooClose).ToList();

            days.Add(new DayReport(
                day,
                LimitFor(child, day),
                extensions.Where(e => e.Date == day).Sum(e => e.Minutes),
                daySessions.Sum(s => s.WatchedSeconds),
                WeightedAverage(daySessions.Select(s => (s.AvgDistanceCm, s.WatchedSeconds))),
                tooClose.Count,
                tooClose.Sum(a => a.DurationSeconds ?? 0),
                dayAlerts.Count(a => a.Type == AlertType.NoFace),
                dayAlerts.Count(a => a.Type == AlertType.Break),
                dayAlerts.Any(a => a.Type == AlertType.TimeLimit),
                daySessions.Count));
        }

        var total = days.Sum(d => d.WatchedSeconds);
        var summary = new ReportSummary(
            total,
            total / days.Count,
            // Khoảng cách TB cả tuần cũng có trọng số theo thời gian xem, tính từ các PHIÊN (không lấy TB của 7 con số ngày).
            WeightedAverage(sessions.Select(s => (s.AvgDistanceCm, s.WatchedSeconds))),
            days.Sum(d => d.TooCloseCount),
            // Vượt giới hạn = xem quá giới hạn gốc của ngày đó (chỉ xảy ra khi được cho thêm giờ).
            days.Count(d => d.WatchedSeconds > d.LimitMinutes * 60));

        return new ReportResult(child.DistanceThresholdCm, days, summary);
    }

    public async Task<List<VideoReport>?> GetVideosAsync(int parentId, int childId, DateOnly date, CancellationToken ct = default)
    {
        if (await FindChildAsync(parentId, childId, ct) is null) return null;
        var (fromUtc, toUtc) = UtcRange(date, date);

        // BR5.4: không lọc RemovedAt – video đã xóa (xóa mềm) vẫn có tiêu đề trong báo cáo cũ.
        var sessions = await db.WatchSessions.AsNoTracking()
            .Where(s => s.ChildId == childId && s.StartAt >= fromUtc && s.StartAt < toUtc)
            .Select(s => new
            {
                s.AllowedVideoId, s.WatchedSeconds, s.AvgDistanceCm,
                s.AllowedVideo.YoutubeVideoId, s.AllowedVideo.Title, s.AllowedVideo.ThumbnailUrl, s.AllowedVideo.RemovedAt,
            })
            .ToListAsync(ct);

        return sessions
            .GroupBy(s => s.AllowedVideoId)
            .Select(g => new VideoReport(
                g.Key, g.First().YoutubeVideoId, g.First().Title, g.First().ThumbnailUrl, g.First().RemovedAt is not null,
                g.Sum(s => s.WatchedSeconds),
                WeightedAverage(g.Select(s => (s.AvgDistanceCm, s.WatchedSeconds))),
                g.Count()))
            .OrderByDescending(v => v.WatchedSeconds)
            .ThenBy(v => v.AllowedVideoId)
            .ToList();
    }

    public async Task<List<AlertReport>?> GetAlertsAsync(int parentId, int childId, DateOnly from, DateOnly to,
        ReportAlertType? type, CancellationToken ct = default)
    {
        if (await FindChildAsync(parentId, childId, ct) is null) return null;
        var (fromUtc, toUtc) = UtcRange(from, to);
        var result = new List<AlertReport>();

        if (type is not ReportAlertType.Extension)
        {
            AlertType? alertType = type is null ? null : (AlertType)(int)type.Value;
            var alerts = await db.AlertEvents.AsNoTracking()
                .Where(a => a.Session.ChildId == childId && a.OccurredAt >= fromUtc && a.OccurredAt < toUtc)
                .Where(a => alertType == null || a.Type == alertType)
                .Select(a => new { a.OccurredAt, a.Type, a.DistanceCm, a.DurationSeconds, a.Session.AllowedVideo.Title })
                .ToListAsync(ct);
            result.AddRange(alerts.Select(a => new AlertReport(
                a.OccurredAt, (ReportAlertType)(int)a.Type, a.DistanceCm, a.DurationSeconds, null, a.Title)));
        }

        if (type is null or ReportAlertType.Extension)
        {
            // "Cho thêm giờ" nằm ở bảng TimeExtension, không phải AlertEvent – gộp vào để phụ huynh xem một chỗ.
            var extensions = await db.TimeExtensions.AsNoTracking()
                .Where(e => e.ChildId == childId && e.Date >= from && e.Date <= to)
                .Select(e => new { e.CreatedAt, e.Minutes })
                .ToListAsync(ct);
            result.AddRange(extensions.Select(e => new AlertReport(
                e.CreatedAt, ReportAlertType.Extension, null, null, e.Minutes, null)));
        }

        return result.OrderByDescending(a => a.OccurredAt).ToList();
    }

    /// <summary>BR5.6: chỉ con của phụ huynh này; con nhà khác coi như không tồn tại (→ 404).</summary>
    private Task<ChildProfile?> FindChildAsync(int parentId, int childId, CancellationToken ct)
        => db.ChildProfiles.AsNoTracking().SingleOrDefaultAsync(c => c.Id == childId && c.ParentId == parentId, ct);

    /// <summary>
    /// BR5.3: trung bình có trọng số theo thời gian xem. Ví dụ phiên 40 phút ở 40 cm và phiên 5 phút ở 20 cm
    /// → (40×40 + 20×5) / 45 ≈ 37,8 cm, chứ không phải (40 + 20) / 2 = 30 cm. Bỏ phiên không đo được.
    /// </summary>
    public static decimal? WeightedAverage(IEnumerable<(decimal? Distance, int Seconds)> items)
    {
        decimal sum = 0;
        long weight = 0;
        foreach (var (distance, seconds) in items)
        {
            if (distance is null || seconds <= 0) continue;
            sum += distance.Value * seconds;
            weight += seconds;
        }
        return weight == 0 ? null : Math.Round(sum / weight, 1);
    }

    /// <summary>Thứ 7, chủ nhật dùng giới hạn cuối tuần. Server không lưu lịch sử cài đặt nên dùng cài đặt hiện tại.</summary>
    private static int LimitFor(ChildProfile child, DateOnly day)
        => day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? child.WeekendLimitMinutes : child.WeekdayLimitMinutes;

    /// <summary>[0 giờ ngày from, 0 giờ ngày sau to) theo giờ Việt Nam, đổi sang UTC để so với CSDL (BR5.1).</summary>
    private static (DateTime From, DateTime To) UtcRange(DateOnly from, DateOnly to)
    {
        var start = DateTime.SpecifyKind(from.ToDateTime(TimeOnly.MinValue) - VietnamTime.Offset, DateTimeKind.Utc);
        var end = DateTime.SpecifyKind(to.AddDays(1).ToDateTime(TimeOnly.MinValue) - VietnamTime.Offset, DateTimeKind.Utc);
        return (start, end);
    }

    private static DateOnly ToVietnamDate(DateTime utc) => DateOnly.FromDateTime(utc + VietnamTime.Offset);
}
