using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SafeEyes.Api.Dtos;

namespace SafeEyes.Api.Tests;

/// <summary>Gọi API Auth qua HTTP như app Android (kiểm tra mã HTTP và thông báo tiếng Việt).</summary>
public class AuthApiTests(TestApiFactory factory) : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string NewEmail() => $"ph-{Guid.NewGuid():N}@gmail.com";

    private static async Task<string?> TitleOf(HttpResponseMessage response)
        => JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("title").GetString();

    [Fact]
    public async Task Register_ThenLogin_ReturnsToken()
    {
        var email = NewEmail();

        var register = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "matkhau123"));
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "matkhau123"));

        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.False(string.IsNullOrEmpty(body!.Token));
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409()
    {
        var email = NewEmail();
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "matkhau123"));

        var again = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "matkhau456"));

        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal("Email này đã được đăng ký", await TitleOf(again));
    }

    [Theory]
    [InlineData("khong-phai-email", "matkhau123", "Email chưa đúng định dạng")]
    [InlineData("an@gmail.com", "ngan", "Mật khẩu phải có ít nhất 8 ký tự")]
    public async Task Register_InvalidInput_Returns400WithVietnameseMessage(string email, string password, string message)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, password));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(message, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_Wrong_Returns401_ThenLocked423AfterFiveTimes()
    {
        var email = NewEmail();
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "matkhau123"));

        var first = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "sai-mat-khau"));
        for (var i = 0; i < 3; i++) await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "sai-mat-khau"));
        var fifth = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "sai-mat-khau"));

        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);
        Assert.Equal("Email hoặc mật khẩu chưa đúng", await TitleOf(first));
        Assert.Equal(HttpStatusCode.Locked, fifth.StatusCode);
        Assert.Equal("Tài khoản tạm khóa, thử lại sau 5 phút", await TitleOf(fifth));
    }
}
