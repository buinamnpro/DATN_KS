using System.Net.Http.Headers;
using System.Net.Http.Json;
using SafeEyes.Api.Dtos;

namespace SafeEyes.Api.Tests;

public static class ApiTestHelpers
{
    /// <summary>Đăng ký một phụ huynh mới (email ngẫu nhiên) và trả về HttpClient đã gắn token.</summary>
    public static async Task<HttpClient> CreateParentClientAsync(this TestApiFactory factory)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest($"ph-{Guid.NewGuid():N}@gmail.com", "matkhau123"));
        response.EnsureSuccessStatusCode();
        var token = (await response.Content.ReadFromJsonAsync<AuthResponse>())!.Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>Năm hiện tại theo giờ Việt Nam, để tính năm sinh hợp lệ trong test.</summary>
    public static int VietnamYear => DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).Year;
}
