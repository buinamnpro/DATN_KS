using System.Collections.Concurrent;

namespace SafeEyes.Api.Services;

/// <summary>
/// Đếm số lần nhập sai mã ghép đôi (E6.2, Q1-7): sai 5 lần liên tiếp → chờ 1 phút.
/// Lúc nhập mã máy trẻ chưa có danh tính, nên đếm theo "khóa" là địa chỉ IP của máy gọi.
/// Lưu trong bộ nhớ server, không lưu CSDL (thiết kế CSDL mục 5): khởi động lại server thì đếm lại từ đầu.
/// Cũng chống dò mã: 1 triệu mã khả dĩ, mỗi IP chỉ thử được 5 mã/phút.
/// </summary>
public interface IPairingAttemptLimiter
{
    /// <summary>Thời điểm hết bị chặn, hoặc null nếu đang được thử.</summary>
    DateTime? BlockedUntil(string key);

    /// <summary>Ghi một lần sai; trả về thời điểm hết chặn nếu lần này đủ 5 lần.</summary>
    DateTime? RegisterFailure(string key);

    void Reset(string key);
}

public class PairingAttemptLimiter(TimeProvider clock) : IPairingAttemptLimiter
{
    public const int MaxFailures = 5;
    public static readonly TimeSpan BlockDuration = TimeSpan.FromMinutes(1);

    private sealed record State(int Failures, DateTime? BlockedUntil);

    private readonly ConcurrentDictionary<string, State> _states = new();

    public DateTime? BlockedUntil(string key)
        => _states.TryGetValue(key, out var s) && s.BlockedUntil > Now() ? s.BlockedUntil : null;

    public DateTime? RegisterFailure(string key)
    {
        var state = _states.AddOrUpdate(key,
            _ => new State(1, null),
            (_, old) => old.BlockedUntil is not null ? new State(1, null) : new State(old.Failures + 1, null));

        if (state.Failures < MaxFailures) return null;

        var until = Now() + BlockDuration;
        _states[key] = new State(0, until);
        return until;
    }

    public void Reset(string key) => _states.TryRemove(key, out _);

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;
}
