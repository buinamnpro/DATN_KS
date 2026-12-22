using Microsoft.AspNetCore.Authentication.JwtBearer;
using SafeEyes.Api.Data;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Auth;

/// <summary>
/// Chạy sau khi chữ ký JWT đã đúng. Với token máy trẻ, kiểm tra thêm máy còn trong CSDL không:
/// phụ huynh gỡ máy (UC1.7) hoặc xóa hồ sơ trẻ → dòng Device bị xóa → token bị từ chối 401 ngay (AC9).
/// Đây là cách làm token "không hết hạn" mà vẫn thu hồi được.
/// </summary>
public static class DeviceTokenValidator
{
    // Chỉ ghi LastSeenAt nếu lần trước đã cách ≥ 1 phút, tránh ghi CSDL ở mọi request.
    private static readonly TimeSpan LastSeenResolution = TimeSpan.FromMinutes(1);

    public static async Task OnTokenValidated(TokenValidatedContext context)
    {
        if (context.Principal?.IsInRole(AppRoles.Device) != true) return; // token phụ huynh: không cần kiểm tra thêm

        var deviceId = context.Principal.FindDeviceId();
        if (deviceId is null)
        {
            context.Fail("Token thiết bị thiếu device_id");
            return;
        }

        var services = context.HttpContext.RequestServices;
        var db = services.GetRequiredService<AppDbContext>();
        var device = await db.Devices.FindAsync([deviceId.Value], context.HttpContext.RequestAborted);
        if (device is null)
        {
            context.Fail("Thiết bị đã bị gỡ");
            return;
        }

        // UC1.7 bước 2: "lần hoạt động gần nhất".
        var now = services.GetRequiredService<TimeProvider>().UtcNowToSecond();
        if (now - device.LastSeenAt >= LastSeenResolution)
        {
            device.LastSeenAt = now;
            await db.SaveChangesAsync(context.HttpContext.RequestAborted);
        }
    }
}
