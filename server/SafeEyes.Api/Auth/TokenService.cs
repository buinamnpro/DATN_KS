using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace SafeEyes.Api.Auth;

/// <summary>Token đã cấp kèm thời điểm hết hạn (UTC).</summary>
public record IssuedToken(string Token, DateTime ExpiresAt);

public interface ITokenService
{
    /// <summary>Tạo JWT cho phụ huynh: chứa Id tài khoản và vai trò Parent.</summary>
    IssuedToken CreateParentToken(int parentId);

    /// <summary>
    /// Tạo JWT cho máy trẻ: chứa DeviceId và vai trò Device, KHÔNG có hạn dùng (Q1-2).
    /// Token chỉ mất hiệu lực khi máy bị gỡ: mỗi lần gọi server kiểm tra máy còn trong CSDL.
    /// </summary>
    string CreateDeviceToken(int deviceId);
}

public class JwtTokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    public IssuedToken CreateParentToken(int parentId)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddDays(_options.ParentTokenDays);

        // Token chỉ chứa Id và vai trò, không chứa email hay mật khẩu.
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, parentId.ToString()),
            new Claim(AppClaims.Role, AppRoles.Parent),
        };
        var credentials = Credentials();

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        return new IssuedToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public string CreateDeviceToken(int deviceId)
    {
        var claims = new[]
        {
            new Claim(AppClaims.DeviceId, deviceId.ToString()),
            new Claim(AppClaims.Role, AppRoles.Device),
        };
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: clock.GetUtcNow().UtcDateTime,
            expires: null, // không hết hạn
            signingCredentials: Credentials());
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private SigningCredentials Credentials() => new(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key)), SecurityAlgorithms.HmacSha256);
}
