using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SafeEyes.Api.Dtos;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

public class HealthApiTests(TestApiFactory factory) : IClassFixture<TestApiFactory>
{
    [Fact]
    public async Task Get_ReturnsOk_WhenDatabaseReachable()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.Equal(new HealthResponse("ok", true), body);
    }

    [Fact]
    public async Task Get_Returns503_WhenDatabaseUnreachable()
    {
        // Nhờ DI: thay HealthService thật bằng bản giả "mất CSDL" mà không sửa controller.
        var client = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IHealthService>();
            s.AddScoped<IHealthService, UnreachableDatabase>();
        })).CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.Equal(new HealthResponse("degraded", false), body);
    }

    private sealed class UnreachableDatabase : IHealthService
    {
        public Task<bool> CanConnectToDatabaseAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(false);
    }
}
