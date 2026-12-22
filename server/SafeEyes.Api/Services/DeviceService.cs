using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;

namespace SafeEyes.Api.Services;

public interface IDeviceService
{
    /// <summary>UC1.7: máy của một trẻ; null nếu trẻ không phải con của phụ huynh này (AC10).</summary>
    Task<List<Device>?> ListAsync(int parentId, int childId, CancellationToken ct = default);

    /// <summary>UC1.7: phụ huynh gỡ máy; false nếu máy không thuộc con của phụ huynh này.</summary>
    Task<bool> RemoveAsync(int parentId, int deviceId, CancellationToken ct = default);

    /// <summary>A7.1: gỡ liên kết ngay trên máy trẻ (sau khi nhập PIN trên máy).</summary>
    Task RemoveSelfAsync(int deviceId, CancellationToken ct = default);

    /// <summary>UC3: hồ sơ + cài đặt của trẻ gắn với máy, kèm bản băm PIN phụ huynh (Q3-6).</summary>
    Task<ChildProfile> GetChildWithParentAsync(int deviceId, CancellationToken ct = default);
}

public class DeviceService(AppDbContext db) : IDeviceService
{
    public async Task<List<Device>?> ListAsync(int parentId, int childId, CancellationToken ct = default)
    {
        var owned = await db.ChildProfiles.AnyAsync(c => c.Id == childId && c.ParentId == parentId, ct);
        if (!owned) return null;
        return await db.Devices.Where(d => d.ChildId == childId).OrderBy(d => d.Id).ToListAsync(ct);
    }

    public async Task<bool> RemoveAsync(int parentId, int deviceId, CancellationToken ct = default)
    {
        // Kiểm tra quyền qua quan hệ Device → ChildProfile → ParentId.
        var device = await db.Devices.SingleOrDefaultAsync(d => d.Id == deviceId && d.Child.ParentId == parentId, ct);
        if (device is null) return false;
        // Xóa dòng Device: lịch sử xem giữ nguyên (WatchSession.DeviceId → NULL), token máy bị từ chối từ lần gọi sau.
        db.Devices.Remove(device);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task RemoveSelfAsync(int deviceId, CancellationToken ct = default)
    {
        if (await db.Devices.FindAsync([deviceId], ct) is { } device)
        {
            db.Devices.Remove(device);
            await db.SaveChangesAsync(ct);
        }
    }

    public Task<ChildProfile> GetChildWithParentAsync(int deviceId, CancellationToken ct = default)
        // Máy chắc chắn tồn tại: DeviceTokenValidator đã kiểm tra trước khi vào controller.
        => db.ChildProfiles.Include(c => c.Parent)
            .SingleAsync(c => c.Devices.Any(d => d.Id == deviceId), ct);
}
