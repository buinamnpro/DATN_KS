using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;

namespace SafeEyes.Api.Services;

public enum SessionStatus
{
    /// <summary>Phiên mới, đã lưu.</summary>
    Created,
    /// <summary>Máy gửi lại phiên đã có (sau khi mất mạng – E6.1): không ghi trùng.</summary>
    AlreadySaved,
    /// <summary>Số liệu vô lý (kết thúc trước khi bắt đầu, thời gian xem dài hơn phiên…).</summary>
    Invalid,
    /// <summary>Video không thuộc danh sách của trẻ gắn với máy này.</summary>
    VideoNotFound,
    /// <summary>Mã phiên đã được dùng cho trẻ khác.</summary>
    Conflict,
}

/// <summary>Dữ liệu một cảnh báo do máy trẻ gửi lên (đã đổi giờ sang UTC).</summary>
public record AlertInput(AlertType Type, DateTime OccurredAt, decimal? DistanceCm, int? DurationSeconds);

/// <summary>Dữ liệu một phiên xem do máy trẻ gửi lên (UC3.6).</summary>
public record SessionInput(Guid ClientSessionId, int AllowedVideoId, DateTime StartAt, DateTime EndAt,
    int WatchedSeconds, decimal? AvgDistanceCm, IReadOnlyList<AlertInput> Alerts);

public record SessionResult(SessionStatus Status, WatchSession? Session = null, string? Error = null);

public interface ISessionService
{
    /// <summary>UC3.6 bước 4: lưu phiên xem + các cảnh báo trong một lần ghi.</summary>
    Task<SessionResult> SaveAsync(int deviceId, SessionInput input, CancellationToken ct = default);
}

public class SessionService(AppDbContext db) : ISessionService
{
    /// <summary>Thời gian xem được phép vượt độ dài phiên một chút (sai số đồng hồ, làm tròn giây).</summary>
    private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(5);
    /// <summary>Một phiên = một video; dài hơn 1 ngày chắc chắn là số liệu sai.</summary>
    private static readonly TimeSpan MaxSessionLength = TimeSpan.FromDays(1);

    public async Task<SessionResult> SaveAsync(int deviceId, SessionInput input, CancellationToken ct = default)
    {
        var childId = await db.Devices.Where(d => d.Id == deviceId).Select(d => d.ChildId).SingleAsync(ct);

        // Gửi lại (E6.1, Q10): mã phiên đã có → trả phiên cũ, không ghi gì thêm.
        var existing = await FindAsync(input.ClientSessionId, ct);
        if (existing is not null) return Duplicate(existing, childId);

        if (Validate(input) is { } error) return new SessionResult(SessionStatus.Invalid, Error: error);

        // Video phải thuộc đúng trẻ của máy. Video đã bị xóa mềm vẫn nhận (A3.2: trẻ xem nốt lần đó).
        var videoOk = await db.AllowedVideos.AnyAsync(v => v.Id == input.AllowedVideoId && v.ChildId == childId, ct);
        if (!videoOk) return new SessionResult(SessionStatus.VideoNotFound);

        var session = new WatchSession
        {
            ClientSessionId = input.ClientSessionId,
            ChildId = childId,
            DeviceId = deviceId,
            AllowedVideoId = input.AllowedVideoId,
            StartAt = ToSecond(input.StartAt),
            EndAt = ToSecond(input.EndAt),
            WatchedSeconds = input.WatchedSeconds,
            AvgDistanceCm = Round(input.AvgDistanceCm),
            Alerts = input.Alerts.Select(a => new AlertEvent
            {
                Type = a.Type,
                OccurredAt = ToSecond(a.OccurredAt),
                // Khoảng cách chỉ có nghĩa với cảnh báo ngồi gần.
                DistanceCm = a.Type == AlertType.TooClose ? Round(a.DistanceCm) : null,
                DurationSeconds = a.DurationSeconds,
            }).ToList(),
        };
        db.WatchSessions.Add(session);
        try
        {
            await db.SaveChangesAsync(ct);   // phiên và cảnh báo vào CSDL cùng lúc (một giao dịch)
        }
        catch (DbUpdateException)
        {
            // Hai lần gửi cùng mã phiên đến cùng lúc: lần sau vướng ràng buộc UNIQUE → coi như đã lưu.
            db.ChangeTracker.Clear();
            existing = await FindAsync(input.ClientSessionId, ct);
            if (existing is null) throw;
            return Duplicate(existing, childId);
        }
        return new SessionResult(SessionStatus.Created, session);
    }

    private Task<WatchSession?> FindAsync(Guid clientSessionId, CancellationToken ct)
        => db.WatchSessions.Include(s => s.Alerts).SingleOrDefaultAsync(s => s.ClientSessionId == clientSessionId, ct);

    private static SessionResult Duplicate(WatchSession existing, int childId)
        => existing.ChildId == childId
            ? new SessionResult(SessionStatus.AlreadySaved, existing)
            : new SessionResult(SessionStatus.Conflict);

    /// <summary>Chặn số liệu vô lý để báo cáo (UC5) không bị sai. Trả câu lỗi hoặc null nếu hợp lệ.</summary>
    private static string? Validate(SessionInput s)
    {
        var length = s.EndAt - s.StartAt;
        if (length < TimeSpan.Zero) return "Thời điểm kết thúc phải sau thời điểm bắt đầu";
        if (length > MaxSessionLength) return "Phiên xem dài quá 1 ngày";
        if (TimeSpan.FromSeconds(s.WatchedSeconds) > length + Tolerance)
            return "Thời gian xem dài hơn thời gian của phiên";
        foreach (var a in s.Alerts)
        {
            if (a.OccurredAt < s.StartAt - Tolerance || a.OccurredAt > s.EndAt + Tolerance)
                return "Có cảnh báo nằm ngoài thời gian của phiên";
            if (a.Type == AlertType.TooClose && a.DistanceCm is null)
                return "Cảnh báo ngồi gần phải có khoảng cách";
        }
        return null;
    }

    // Cột DATETIME lưu đến giây; DECIMAL(5,1) lưu 1 chữ số thập phân.
    private static DateTime ToSecond(DateTime t) => t.AddTicks(-(t.Ticks % TimeSpan.TicksPerSecond));
    private static decimal? Round(decimal? d) => d is null ? null : Math.Round(d.Value, 1);
}
