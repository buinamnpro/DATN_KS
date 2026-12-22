using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;

namespace SafeEyes.Api.Services;

public enum ChildStatus
{
    Success,
    /// <summary>Tuổi ngoài khoảng 4–12 (quyết định Q11, AC6).</summary>
    InvalidAge,
    /// <summary>Không có hồ sơ, HOẶC hồ sơ thuộc phụ huynh khác (BR1.5, AC10).</summary>
    NotFound,
}

public record ChildResult(ChildStatus Status, ChildProfile? Child = null);

public enum SettingsStatus { Success, Invalid, NotFound }

public record SettingsResult(SettingsStatus Status, ChildProfile? Child = null, string? Error = null);

public interface IChildService
{
    /// <summary>Danh sách con của đúng phụ huynh này.</summary>
    Task<List<ChildProfile>> ListAsync(int parentId, CancellationToken ct = default);

    /// <summary>UC1.4: thêm hồ sơ trẻ với cài đặt mặc định (UC4.1).</summary>
    Task<ChildResult> CreateAsync(int parentId, string name, int birthYear, CancellationToken ct = default);

    /// <summary>A4.1: sửa tên, năm sinh.</summary>
    Task<ChildResult> UpdateAsync(int parentId, int childId, string name, int birthYear, CancellationToken ct = default);

    /// <summary>A4.2: xóa hẳn hồ sơ; CSDL tự xóa theo video, phiên xem, cảnh báo, máy đã ghép (Q1-6).</summary>
    Task<ChildStatus> DeleteAsync(int parentId, int childId, CancellationToken ct = default);

    /// <summary>UC4.1: cài đặt hiện tại của trẻ; null nếu không phải con mình.</summary>
    Task<ChildProfile?> GetAsync(int parentId, int childId, CancellationToken ct = default);

    /// <summary>UC4.1: lưu cài đặt sau khi kiểm tra phạm vi (BR4.1).</summary>
    Task<SettingsResult> UpdateSettingsAsync(int parentId, int childId, ChildSettings settings, CancellationToken ct = default);
}

public class ChildService(AppDbContext db, TimeProvider clock) : IChildService
{
    // Quyết định Q11: ứng dụng dành cho trẻ 4–12 tuổi.
    public const int MinAge = 4;
    public const int MaxAge = 12;

    public Task<List<ChildProfile>> ListAsync(int parentId, CancellationToken ct = default)
        => db.ChildProfiles.Where(c => c.ParentId == parentId).OrderBy(c => c.Id).ToListAsync(ct);

    public async Task<ChildResult> CreateAsync(int parentId, string name, int birthYear, CancellationToken ct = default)
    {
        if (!IsAgeAllowed(birthYear)) return new ChildResult(ChildStatus.InvalidAge);

        var child = new ChildProfile
        {
            ParentId = parentId,
            Name = name.Trim(),
            BirthYear = (short)birthYear,
            // Không gán 4 cột cài đặt: dùng giá trị mặc định 60/90/20/30 khai báo trong entity.
            CreatedAt = clock.UtcNowToSecond(),
        };
        db.ChildProfiles.Add(child);
        await db.SaveChangesAsync(ct);
        return new ChildResult(ChildStatus.Success, child);
    }

    public async Task<ChildResult> UpdateAsync(int parentId, int childId, string name, int birthYear, CancellationToken ct = default)
    {
        var child = await FindOwnedAsync(parentId, childId, ct);
        if (child is null) return new ChildResult(ChildStatus.NotFound);
        if (!IsAgeAllowed(birthYear)) return new ChildResult(ChildStatus.InvalidAge);

        child.Name = name.Trim();
        child.BirthYear = (short)birthYear;
        await db.SaveChangesAsync(ct);
        return new ChildResult(ChildStatus.Success, child);
    }

    public async Task<ChildStatus> DeleteAsync(int parentId, int childId, CancellationToken ct = default)
    {
        var child = await FindOwnedAsync(parentId, childId, ct);
        if (child is null) return ChildStatus.NotFound;

        db.ChildProfiles.Remove(child);
        await db.SaveChangesAsync(ct);
        return ChildStatus.Success;
    }

    public Task<ChildProfile?> GetAsync(int parentId, int childId, CancellationToken ct = default)
        => FindOwnedAsync(parentId, childId, ct);

    public async Task<SettingsResult> UpdateSettingsAsync(int parentId, int childId, ChildSettings settings, CancellationToken ct = default)
    {
        var child = await FindOwnedAsync(parentId, childId, ct);
        if (child is null) return new SettingsResult(SettingsStatus.NotFound);
        if (SettingsPolicy.Validate(settings) is { } error) return new SettingsResult(SettingsStatus.Invalid, Error: error);

        child.WeekdayLimitMinutes = settings.WeekdayLimitMinutes;
        child.WeekendLimitMinutes = settings.WeekendLimitMinutes;
        child.BreakIntervalMinutes = settings.BreakIntervalMinutes;
        child.DistanceThresholdCm = settings.DistanceThresholdCm;
        await db.SaveChangesAsync(ct);
        return new SettingsResult(SettingsStatus.Success, child);
    }

    /// <summary>
    /// Chỉ tìm hồ sơ khi đúng là con của phụ huynh đang gọi. Lọc theo ParentId ngay trong câu truy vấn,
    /// nên hồ sơ của nhà khác coi như không tồn tại → trả 404, không để lộ "có hồ sơ số 5" (AC10).
    /// </summary>
    private Task<ChildProfile?> FindOwnedAsync(int parentId, int childId, CancellationToken ct)
        => db.ChildProfiles.SingleOrDefaultAsync(c => c.Id == childId && c.ParentId == parentId, ct);

    /// <summary>Tuổi = năm nay (giờ Việt Nam) − năm sinh, phải trong 4–12.</summary>
    private bool IsAgeAllowed(int birthYear)
    {
        var age = VietnamTime.Now(clock).Year - birthYear;
        return age is >= MinAge and <= MaxAge;
    }
}
