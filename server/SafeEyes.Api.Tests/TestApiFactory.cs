using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SafeEyes.Api.Data;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

/// <summary>
/// Chạy server thật trong bộ nhớ để gọi API như app Android,
/// nhưng thay MySQL bằng CSDL InMemory → test chạy được trên mọi máy, không cần MySQL.
/// </summary>
public class TestApiFactory : WebApplicationFactory<Program>
{
    public const string TestJwtKey = "test-only-jwt-key-0123456789-abcdefghij";

    private readonly string _databaseName = $"test-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // Chuỗi giả chỉ để Program.cs không báo thiếu cấu hình; MySQL sẽ bị thay bên dưới.
        builder.UseSetting("ConnectionStrings:Default", "Server=unused;Database=unused;");
        // Khóa JWT chỉ dùng cho test (không phải khóa thật).
        builder.UseSetting("Jwt:Key", TestJwtKey);

        builder.ConfigureTestServices(services =>
        {
            // Gỡ cấu hình MySQL đã đăng ký trong Program.cs rồi đăng ký InMemory.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_databaseName));

            // Thay YouTube thật bằng bản giả: test không phụ thuộc mạng.
            services.RemoveAll<IYoutubeOEmbedClient>();
            services.AddSingleton<IYoutubeOEmbedClient, FakeOEmbedClient>();
        });
    }
}
