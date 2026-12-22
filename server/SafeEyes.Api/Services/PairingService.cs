using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Auth;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;

namespace SafeEyes.Api.Services;

public enum PairStatus
{
    Success,
    /// <summary>E6.1: mã sai / hết hạn / đã dùng (gộp chung một câu báo).</summary>
    InvalidCode,
    /// <summary>E6.2: sai 5 lần → chờ 1 phút.</summary>
    TooManyAttempts,
}

public record PairResult(PairStatus Status, string? DeviceToken = null, ChildProfile? Child = null,
    int? DeviceId = null, DateTime? BlockedUntil = null);

public interface IPairingService
{
    /// <summary>UC1.5: tạo mã 6 số hạn 10 phút cho trẻ; null nếu trẻ không phải con của phụ huynh này.</summary>
    Task<PairingCode?> CreateCodeAsync(int parentId, int childId, CancellationToken ct = default);

    /// <summary>
    /// UC1.6: máy trẻ gửi mã → tạo thiết bị, cấp token thiết bị.
    /// previousDeviceId: máy đang có token cũ (đã ghép với trẻ khác) → xóa liên kết cũ (E6.3).
    /// </summary>
    Task<PairResult> PairAsync(string code, string deviceName, int? previousDeviceId, string clientKey,
        CancellationToken ct = default);
}

public class PairingService(AppDbContext db, ITokenService tokens, IPairingAttemptLimiter limiter, TimeProvider clock)
    : IPairingService
{
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);

    public async Task<PairingCode?> CreateCodeAsync(int parentId, int childId, CancellationToken ct = default)
    {
        var owned = await db.ChildProfiles.AnyAsync(c => c.Id == childId && c.ParentId == parentId, ct);
        if (!owned) return null;

        var now = clock.UtcNowToSecond();

        // A5.1 / BR1.3: mỗi trẻ chỉ một mã còn hiệu lực → cho các mã cũ hết hạn ngay.
        var oldCodes = await db.PairingCodes
            .Where(p => p.ChildId == childId && p.UsedAt == null && p.ExpiresAt > now)
            .ToListAsync(ct);
        foreach (var old in oldCodes) old.ExpiresAt = now;

        var code = new PairingCode
        {
            ChildId = childId,
            Code = await GenerateUniqueCodeAsync(now, ct),
            ExpiresAt = now + CodeLifetime,
            CreatedAt = now,
        };
        db.PairingCodes.Add(code);
        await db.SaveChangesAsync(ct);
        return code;
    }

    public async Task<PairResult> PairAsync(string code, string deviceName, int? previousDeviceId, string clientKey,
        CancellationToken ct = default)
    {
        if (limiter.BlockedUntil(clientKey) is { } blocked)
        {
            return new PairResult(PairStatus.TooManyAttempts, BlockedUntil: blocked);
        }

        var now = clock.UtcNowToSecond();
        var pairing = await db.PairingCodes
            .Include(p => p.Child)
            .SingleOrDefaultAsync(p => p.Code == code.Trim() && p.UsedAt == null && p.ExpiresAt > now, ct);

        if (pairing is null)
        {
            var until = limiter.RegisterFailure(clientKey);
            return until is null
                ? new PairResult(PairStatus.InvalidCode)
                : new PairResult(PairStatus.TooManyAttempts, BlockedUntil: until);
        }

        // Dùng 1 lần (BR1.3).
        pairing.UsedAt = now;

        // E6.3: một máy chỉ gắn một trẻ → bỏ liên kết cũ của chính máy này (nếu còn).
        if (previousDeviceId is { } oldId && await db.Devices.FindAsync([oldId], ct) is { } oldDevice)
        {
            db.Devices.Remove(oldDevice);
        }

        var device = new Device
        {
            ChildId = pairing.ChildId,
            DeviceName = deviceName.Trim(),
            CreatedAt = now,
            LastSeenAt = now,
        };
        db.Devices.Add(device);
        await db.SaveChangesAsync(ct);
        limiter.Reset(clientKey);

        return new PairResult(PairStatus.Success, tokens.CreateDeviceToken(device.Id), pairing.Child, device.Id);
    }

    /// <summary>
    /// Mã 6 số từ bộ sinh số ngẫu nhiên an toàn (RandomNumberGenerator, không dùng Random thường vì đoán được).
    /// Tránh trùng với mã khác đang còn hiệu lực để một mã chỉ trỏ tới đúng một trẻ.
    /// </summary>
    private async Task<string> GenerateUniqueCodeAsync(DateTime now, CancellationToken ct)
    {
        while (true)
        {
            var candidate = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            var inUse = await db.PairingCodes.AnyAsync(p => p.Code == candidate && p.UsedAt == null && p.ExpiresAt > now, ct);
            if (!inUse) return candidate;
        }
    }
}
