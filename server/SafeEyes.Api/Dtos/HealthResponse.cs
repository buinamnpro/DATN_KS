namespace SafeEyes.Api.Dtos;

/// <summary>Kết quả của GET /api/health.</summary>
/// <param name="Status">"ok" nếu mọi thứ chạy bình thường, "degraded" nếu không nối được CSDL.</param>
/// <param name="Database">true nếu nối được MySQL.</param>
public record HealthResponse(string Status, bool Database);
