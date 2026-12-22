namespace SafeEyes.Api.Auth;

/// <summary>
/// Cấu hình JWT, đọc từ mục "Jwt" trong appsettings.
/// Key bí mật chỉ nằm trong appsettings.Development.json (không đưa lên git).
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    /// <summary>Khóa ký token, tối thiểu 32 ký tự (256 bit) cho thuật toán HMAC-SHA256.</summary>
    public string Key { get; set; } = "";
    /// <summary>Token phụ huynh hết hạn sau 30 ngày (Q1-2).</summary>
    public int ParentTokenDays { get; set; } = 30;
}
