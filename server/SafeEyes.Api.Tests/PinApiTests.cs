using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using SafeEyes.Api.Auth;
using SafeEyes.Api.Dtos;

namespace SafeEyes.Api.Tests;

/// <summary>API đặt/đổi PIN và kiểm tra token (AC3, AC4, một phần AC11).</summary>
public class PinApiTests(TestApiFactory factory) : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> RegisterAndGetTokenAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest($"ph-{Guid.NewGuid():N}@gmail.com", "matkhau123"));
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!.Token;
    }

    private Task<HttpResponseMessage> PutPinAsync(string? token, SetPinRequest body)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, "/api/auth/pin") { Content = JsonContent.Create(body) };
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return _client.SendAsync(request);
    }

    /// <summary>Tự ký một token với khóa, vai trò, thời hạn tùy ý để thử các trường hợp xấu.</summary>
    private static string MakeToken(string key, string role, DateTime expires)
    {
        var token = new JwtSecurityToken("SafeEyes.Api", "SafeEyes.App",
            [new Claim(AppClaims.Subject, "1"), new Claim(AppClaims.Role, role)],
            notBefore: expires.AddDays(-30), expires: expires,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // ---------- AC3: không có token / token sai → 401 ----------

    public static TheoryData<string?> BadTokens => new()
    {
        null,                                   // không gửi token
        "day-khong-phai-token",                 // chuỗi linh tinh
        MakeToken("khoa-cua-ke-gia-mao-0123456789-abcdef", AppRoles.Parent, DateTime.UtcNow.AddDays(1)), // ký bằng khóa khác
        MakeToken(TestApiFactory.TestJwtKey, AppRoles.Parent, DateTime.UtcNow.AddDays(-1)),           // đã hết hạn (A2.1)
    };

    [Theory]
    [MemberData(nameof(BadTokens))]
    public async Task SetPin_WithoutValidToken_Returns401(string? token)
    {
        var response = await PutPinAsync(token, new SetPinRequest("2580", null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SetPin_WithForgedDeviceToken_Returns401()
    {
        // Token "máy trẻ" tự chế, không trỏ tới máy nào trong CSDL → bị từ chối ngay.
        // (Token máy thật gọi API phụ huynh → 403: xem DevicesApiTests.DeviceToken_CannotCallParentApis.)
        var deviceToken = MakeToken(TestApiFactory.TestJwtKey, AppRoles.Device, DateTime.UtcNow.AddDays(1));

        var response = await PutPinAsync(deviceToken, new SetPinRequest("2580", null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- AC4: đặt / đổi PIN ----------

    [Fact]
    public async Task SetPin_ThenChange_Flow()
    {
        var token = await RegisterAndGetTokenAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await PutPinAsync(token, new SetPinRequest("2580", null))).StatusCode);

        var easy = await PutPinAsync(token, new SetPinRequest("1234", "matkhau123"));
        Assert.Equal(HttpStatusCode.BadRequest, easy.StatusCode);
        Assert.Contains("Mã PIN quá dễ đoán", await easy.Content.ReadAsStringAsync());

        var noPassword = await PutPinAsync(token, new SetPinRequest("1357", null));
        Assert.Equal(HttpStatusCode.BadRequest, noPassword.StatusCode);

        var wrongPassword = await PutPinAsync(token, new SetPinRequest("1357", "sai-mat-khau"));
        Assert.Equal(HttpStatusCode.Forbidden, wrongPassword.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await PutPinAsync(token, new SetPinRequest("1357", "matkhau123"))).StatusCode);
    }
}
