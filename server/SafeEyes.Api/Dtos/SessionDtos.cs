using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using SafeEyes.Api.Data.Entities;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Dtos;

/// <summary>
/// Một cảnh báo trong phiên. Type gửi dạng chữ: "TooClose", "NoFace" (UC3), "Break", "TimeLimit" (UC4).
/// Giờ gửi kèm múi giờ (ví dụ "2026-12-22T15:00:05+07:00") để server đổi đúng sang UTC.
/// </summary>
public record AlertRequest(
    [property: JsonConverter(typeof(JsonStringEnumConverter<AlertType>))] AlertType Type,
    DateTimeOffset OccurredAt,
    [Range(0, 999, ErrorMessage = "Khoảng cách không hợp lệ")] decimal? DistanceCm,
    [Range(0, 86400, ErrorMessage = "Thời gian dừng không hợp lệ")] int? DurationSeconds);

/// <summary>Một phiên xem máy trẻ gửi lên khi rời màn hình video (UC3.6).</summary>
public record SessionRequest(
    Guid ClientSessionId,
    int AllowedVideoId,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    [Range(0, 86400, ErrorMessage = "Thời gian xem không hợp lệ")] int WatchedSeconds,
    [Range(0, 999, ErrorMessage = "Khoảng cách không hợp lệ")] decimal? AvgDistanceCm,
    [MaxLength(500, ErrorMessage = "Quá nhiều cảnh báo trong một phiên")] List<AlertRequest>? Alerts)
{
    public SessionInput ToInput() => new(ClientSessionId, AllowedVideoId, StartAt.UtcDateTime, EndAt.UtcDateTime,
        WatchedSeconds, AvgDistanceCm,
        (Alerts ?? []).Select(a => new AlertInput(a.Type, a.OccurredAt.UtcDateTime, a.DistanceCm, a.DurationSeconds)).ToList());
}

/// <summary>Kết quả lưu phiên: Id trên server, số cảnh báo đã lưu.</summary>
public record SessionResponse(int Id, Guid ClientSessionId, int AlertCount)
{
    public static SessionResponse From(WatchSession s) => new(s.Id, s.ClientSessionId, s.Alerts.Count);
}
