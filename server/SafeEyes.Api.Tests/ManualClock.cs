namespace SafeEyes.Api.Tests;

/// <summary>Đồng hồ giả: test tự "tua" thời gian, ví dụ thử khóa 5 phút mà không phải chờ thật.</summary>
public class ManualClock(DateTimeOffset start) : TimeProvider
{
    public DateTimeOffset Now { get; private set; } = start;

    public override DateTimeOffset GetUtcNow() => Now;

    public void Advance(TimeSpan by) => Now += by;
}
