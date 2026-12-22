using System.Text.Json.Serialization;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Dtos;

public record DayReportResponse(
    DateOnly Date, int LimitMinutes, int ExtensionMinutes, int WatchedSeconds, decimal? AvgDistanceCm,
    int TooCloseCount, int TooClosePausedSeconds, int NoFaceCount, int BreakCount, bool TimeLimitReached, int SessionCount)
{
    public static DayReportResponse From(DayReport d) => new(d.Date, d.LimitMinutes, d.ExtensionMinutes, d.WatchedSeconds,
        d.AvgDistanceCm, d.TooCloseCount, d.TooClosePausedSeconds, d.NoFaceCount, d.BreakCount, d.TimeLimitReached, d.SessionCount);
}

public record ReportSummaryResponse(int TotalWatchedSeconds, int AvgWatchedSecondsPerDay, decimal? AvgDistanceCm,
    int TooCloseCount, int DaysOverLimit);

/// <summary>Kết quả GET reports: số liệu từng ngày + tổng kết. Báo cáo ngày = from==to; báo cáo tuần = 7 ngày.</summary>
public record ReportResponse(DateOnly From, DateOnly To, int DistanceThresholdCm, List<DayReportResponse> Days,
    ReportSummaryResponse Summary)
{
    public static ReportResponse Create(DateOnly from, DateOnly to, ReportResult r) => new(from, to, r.DistanceThresholdCm,
        r.Days.Select(DayReportResponse.From).ToList(),
        new ReportSummaryResponse(r.Summary.TotalWatchedSeconds, r.Summary.AvgWatchedSecondsPerDay, r.Summary.AvgDistanceCm,
            r.Summary.TooCloseCount, r.Summary.DaysOverLimit));
}

public record VideoReportResponse(int AllowedVideoId, string YoutubeVideoId, string Title, string ThumbnailUrl,
    bool IsRemoved, int WatchedSeconds, decimal? AvgDistanceCm, int SessionCount)
{
    public static VideoReportResponse From(VideoReport v) => new(v.AllowedVideoId, v.YoutubeVideoId, v.Title,
        v.ThumbnailUrl, v.IsRemoved, v.WatchedSeconds, v.AvgDistanceCm, v.SessionCount);
}

public record AlertReportResponse(
    DateTime OccurredAt,
    [property: JsonConverter(typeof(JsonStringEnumConverter<ReportAlertType>))] ReportAlertType Type,
    decimal? DistanceCm, int? DurationSeconds, int? Minutes, string? VideoTitle)
{
    // Giờ trong CSDL là UTC; đánh dấu Kind=Utc để JSON có chữ "Z", app tự đổi sang giờ máy.
    public static AlertReportResponse From(AlertReport a) => new(DateTime.SpecifyKind(a.OccurredAt, DateTimeKind.Utc),
        a.Type, a.DistanceCm, a.DurationSeconds, a.Minutes, a.VideoTitle);
}
