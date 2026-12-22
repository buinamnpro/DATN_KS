using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;

namespace SafeEyes.Api.Services;

public enum VideoStatus
{
    Success,
    /// <summary>E1.1: không phải link video YouTube lẻ (AC2).</summary>
    InvalidLink,
    /// <summary>E1.2: video không tồn tại / riêng tư / không cho nhúng.</summary>
    NotPlayable,
    /// <summary>E1.4: không kết nối được YouTube.</summary>
    Unavailable,
    /// <summary>Có trẻ không thuộc phụ huynh này (BR2.4, AC7).</summary>
    ChildNotFound,
}

/// <summary>Kết quả thêm video cho từng trẻ (Q2-2: thêm cho nhiều trẻ cùng lúc).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AddOutcome>))]
public enum AddOutcome
{
    Added,
    /// <summary>Q2-6: video từng bị xóa → khôi phục dòng cũ.</summary>
    Restored,
    /// <summary>E1.3, BR2.2: đã có trong danh sách → không thêm trùng (AC5).</summary>
    AlreadyExists,
}

public record VideoPreview(string YoutubeVideoId, string Title, string ChannelTitle, string ThumbnailUrl);

public record LookupResult(VideoStatus Status, VideoPreview? Preview = null);

public record ChildAddResult(int ChildId, AddOutcome Outcome, AllowedVideo Video);

public record AddResult(VideoStatus Status, VideoPreview? Preview = null, List<ChildAddResult>? Children = null);

public interface IVideoService
{
    /// <summary>UC2.1 bước 3: tách mã video, hỏi oEmbed, trả thông tin xem trước.</summary>
    Task<LookupResult> LookupAsync(string? url, CancellationToken ct = default);

    /// <summary>UC2.1 bước 5: thêm video cho một hoặc nhiều trẻ của phụ huynh.</summary>
    Task<AddResult> AddAsync(int parentId, string url, IReadOnlyCollection<int> childIds, CancellationToken ct = default);

    /// <summary>UC2.2: danh sách video (chưa xóa) của một trẻ, mới nhất ở trên. Null nếu không phải con mình.</summary>
    Task<List<AllowedVideo>?> ListAsync(int parentId, int childId, CancellationToken ct = default);

    /// <summary>UC2.3: xóa mềm (Q2-5) – ghi RemovedAt, báo cáo cũ vẫn còn tiêu đề (BR2.5).</summary>
    Task<bool> RemoveAsync(int parentId, int childId, int videoId, CancellationToken ct = default);

    /// <summary>Q3-5: máy trẻ báo video không phát được → phụ huynh thấy dấu ⚠.</summary>
    Task<bool> MarkUnplayableAsync(int deviceId, int videoId, CancellationToken ct = default);

    /// <summary>UC3.1: video máy trẻ được xem – bỏ video đã xóa và video "⚠ Không xem được" (Q2-7).</summary>
    Task<List<AllowedVideo>> ListForDeviceAsync(int deviceId, CancellationToken ct = default);
}

public class VideoService(AppDbContext db, IYoutubeOEmbedClient oEmbed, TimeProvider clock) : IVideoService
{
    public async Task<LookupResult> LookupAsync(string? url, CancellationToken ct = default)
    {
        if (!YoutubeUrlParser.TryGetVideoId(url, out var videoId)) return new LookupResult(VideoStatus.InvalidLink);

        var info = await oEmbed.GetAsync(videoId, ct);
        return info.Status switch
        {
            OEmbedStatus.Found => new LookupResult(VideoStatus.Success,
                new VideoPreview(videoId, info.Title, info.ChannelTitle, info.ThumbnailUrl)),
            OEmbedStatus.NotPlayable => new LookupResult(VideoStatus.NotPlayable),
            _ => new LookupResult(VideoStatus.Unavailable),
        };
    }

    public async Task<AddResult> AddAsync(int parentId, string url, IReadOnlyCollection<int> childIds, CancellationToken ct = default)
    {
        if (!YoutubeUrlParser.TryGetVideoId(url, out _)) return new AddResult(VideoStatus.InvalidLink);

        // BR2.4: mọi trẻ được chọn phải là con của phụ huynh này; sai một bé là từ chối cả yêu cầu.
        var ids = childIds.Distinct().ToList();
        var ownedCount = await db.ChildProfiles.CountAsync(c => ids.Contains(c.Id) && c.ParentId == parentId, ct);
        if (ids.Count == 0 || ownedCount != ids.Count) return new AddResult(VideoStatus.ChildNotFound);

        // Server tự hỏi YouTube (Q2-1), không tin tiêu đề/ảnh do app gửi lên.
        var lookup = await LookupAsync(url, ct);
        if (lookup.Status != VideoStatus.Success) return new AddResult(lookup.Status);
        var preview = lookup.Preview!;

        var existing = await db.AllowedVideos
            .Where(v => ids.Contains(v.ChildId) && v.YoutubeVideoId == preview.YoutubeVideoId)
            .ToDictionaryAsync(v => v.ChildId, ct);

        var now = clock.UtcNowToSecond();
        var results = new List<ChildAddResult>();
        foreach (var childId in ids)
        {
            if (existing.TryGetValue(childId, out var video))
            {
                if (video.RemovedAt is null)
                {
                    results.Add(new ChildAddResult(childId, AddOutcome.AlreadyExists, video));
                    continue;
                }
                // Q2-6: khôi phục dòng cũ (giữ nguyên Id → các phiên xem cũ vẫn trỏ đúng video).
                video.RemovedAt = null;
                video.UnplayableAt = null;
                Fill(video, preview, now);
                results.Add(new ChildAddResult(childId, AddOutcome.Restored, video));
            }
            else
            {
                video = new AllowedVideo
                {
                    ChildId = childId,
                    YoutubeVideoId = preview.YoutubeVideoId,
                    Title = preview.Title,
                    ChannelTitle = preview.ChannelTitle,
                    ThumbnailUrl = preview.ThumbnailUrl,
                    AddedAt = now,
                };
                db.AllowedVideos.Add(video);
                results.Add(new ChildAddResult(childId, AddOutcome.Added, video));
            }
        }

        await db.SaveChangesAsync(ct);
        return new AddResult(VideoStatus.Success, preview, results);
    }

    public async Task<List<AllowedVideo>?> ListAsync(int parentId, int childId, CancellationToken ct = default)
    {
        var owned = await db.ChildProfiles.AnyAsync(c => c.Id == childId && c.ParentId == parentId, ct);
        if (!owned) return null;

        return await db.AllowedVideos
            .Where(v => v.ChildId == childId && v.RemovedAt == null)
            .OrderByDescending(v => v.AddedAt).ThenByDescending(v => v.Id)
            .ToListAsync(ct);
    }

    public async Task<bool> RemoveAsync(int parentId, int childId, int videoId, CancellationToken ct = default)
    {
        // Lọc theo cả trẻ lẫn phụ huynh: không xóa được video của nhà khác (BR2.4).
        var video = await db.AllowedVideos.SingleOrDefaultAsync(v => v.Id == videoId && v.ChildId == childId
            && v.Child.ParentId == parentId && v.RemovedAt == null, ct);
        if (video is null) return false;

        video.RemovedAt = clock.UtcNowToSecond();
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> MarkUnplayableAsync(int deviceId, int videoId, CancellationToken ct = default)
    {
        // Máy chỉ báo được video trong danh sách của chính trẻ gắn với máy đó.
        var video = await db.AllowedVideos.SingleOrDefaultAsync(v => v.Id == videoId
            && db.Devices.Any(d => d.Id == deviceId && d.ChildId == v.ChildId), ct);
        if (video is null) return false;

        // Báo nhiều lần vẫn giữ thời điểm báo đầu tiên.
        video.UnplayableAt ??= clock.UtcNowToSecond();
        await db.SaveChangesAsync(ct);
        return true;
    }

    public Task<List<AllowedVideo>> ListForDeviceAsync(int deviceId, CancellationToken ct = default)
        => db.AllowedVideos
            .Where(v => v.RemovedAt == null && v.UnplayableAt == null
                && db.Devices.Any(d => d.Id == deviceId && d.ChildId == v.ChildId))
            .OrderByDescending(v => v.AddedAt).ThenByDescending(v => v.Id)
            .ToListAsync(ct);

    private static void Fill(AllowedVideo video, VideoPreview p, DateTime now)
    {
        // Cập nhật lại tiêu đề/ảnh (chủ kênh có thể đã đổi) và đưa video lên đầu danh sách.
        video.Title = p.Title;
        video.ChannelTitle = p.ChannelTitle;
        video.ThumbnailUrl = p.ThumbnailUrl;
        video.AddedAt = now;
    }
}
