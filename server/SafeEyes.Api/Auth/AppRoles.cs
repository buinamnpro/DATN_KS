namespace SafeEyes.Api.Auth;

/// <summary>
/// Hai loại token của hệ thống. Vai trò nằm trong token, nên server biết
/// ai đang gọi: phụ huynh hay máy của trẻ (BR1.1, AC11).
/// </summary>
public static class AppRoles
{
    public const string Parent = "Parent";
    public const string Device = "Device";
}

/// <summary>Tên claim dùng trong token (giữ tên ngắn chuẩn JWT, không đổi sang tên dài kiểu .NET).</summary>
public static class AppClaims
{
    public const string Subject = "sub";
    public const string Role = "role";
    /// <summary>Id thiết bị trong token máy trẻ (UC1.6).</summary>
    public const string DeviceId = "device_id";
}
