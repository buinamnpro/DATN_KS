using System.Security.Claims;

namespace SafeEyes.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Lấy Id tài khoản phụ huynh từ token đã được kiểm tra chữ ký.
    /// Server KHÔNG tin Id do app gửi trong body/URL, chỉ tin Id trong token (chống giả mạo, AC10).
    /// </summary>
    public static int GetParentId(this ClaimsPrincipal user)
        => int.Parse(user.FindFirstValue(AppClaims.Subject)
                     ?? throw new InvalidOperationException("Token không có claim sub"));

    /// <summary>Id thiết bị trong token máy trẻ; null nếu không phải token thiết bị.</summary>
    public static int? FindDeviceId(this ClaimsPrincipal user)
        => user.IsInRole(AppRoles.Device) && int.TryParse(user.FindFirstValue(AppClaims.DeviceId), out var id)
            ? id
            : null;

    public static int GetDeviceId(this ClaimsPrincipal user)
        => user.FindDeviceId() ?? throw new InvalidOperationException("Không phải token thiết bị");
}
