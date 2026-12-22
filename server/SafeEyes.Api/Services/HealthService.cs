using SafeEyes.Api.Data;

namespace SafeEyes.Api.Services;

public interface IHealthService
{
    /// <summary>Trả về true nếu server mở được kết nối tới CSDL.</summary>
    Task<bool> CanConnectToDatabaseAsync(CancellationToken cancellationToken = default);
}

public class HealthService(AppDbContext db) : IHealthService
{
    public Task<bool> CanConnectToDatabaseAsync(CancellationToken cancellationToken = default)
        => db.Database.CanConnectAsync(cancellationToken);
}
