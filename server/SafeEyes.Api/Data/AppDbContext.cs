using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Data.Entities;

namespace SafeEyes.Api.Data;

/// <summary>
/// Cửa ngõ duy nhất vào CSDL. EF Core DbContext đã đóng vai trò Repository + Unit of Work,
/// nên server không viết thêm lớp Repository riêng (xem CLAUDE.md mục 5).
/// Mọi ràng buộc dưới đây khớp từ điển dữ liệu ở docs/specs/01-thiet-ke-csdl.md mục 3.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ParentAccount> ParentAccounts => Set<ParentAccount>();
    public DbSet<ParentDevice> ParentDevices => Set<ParentDevice>();
    public DbSet<ChildProfile> ChildProfiles => Set<ChildProfile>();
    public DbSet<PairingCode> PairingCodes => Set<PairingCode>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<AllowedVideo> AllowedVideos => Set<AllowedVideo>();
    public DbSet<WatchSession> WatchSessions => Set<WatchSession>();
    public DbSet<AlertEvent> AlertEvents => Set<AlertEvent>();
    public DbSet<TimeExtension> TimeExtensions => Set<TimeExtension>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Thiết kế dùng DATETIME (đến giây, giá trị UTC) cho mọi cột thời gian.
        configurationBuilder.Properties<DateTime>().HaveColumnType("datetime");
        configurationBuilder.Properties<DateTime?>().HaveColumnType("datetime");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // 3.1 ParentAccount
        modelBuilder.Entity<ParentAccount>(e =>
        {
            e.ToTable("ParentAccount");
            e.Property(x => x.Email).HasMaxLength(255);
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.PasswordHash).HasMaxLength(100);
            e.Property(x => x.PinHash).HasMaxLength(100);
            e.Property(x => x.FailedLoginCount).HasDefaultValue(0);
        });

        // 3.2 ParentDevice
        modelBuilder.Entity<ParentDevice>(e =>
        {
            e.ToTable("ParentDevice");
            e.Property(x => x.FcmToken).HasMaxLength(255);
            e.HasIndex(x => x.FcmToken).IsUnique();
            e.HasOne(x => x.Parent).WithMany(p => p.Devices)
                .HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Cascade);
        });

        // 3.3 ChildProfile – CHECK để CSDL tự chặn giá trị ngoài khoảng cho phép.
        modelBuilder.Entity<ChildProfile>(e =>
        {
            e.ToTable("ChildProfile", t =>
            {
                t.HasCheckConstraint("CK_ChildProfile_WeekdayLimit", "`WeekdayLimitMinutes` BETWEEN 15 AND 240");
                t.HasCheckConstraint("CK_ChildProfile_WeekendLimit", "`WeekendLimitMinutes` BETWEEN 15 AND 240");
                t.HasCheckConstraint("CK_ChildProfile_BreakInterval", "`BreakIntervalMinutes` BETWEEN 10 AND 40");
                t.HasCheckConstraint("CK_ChildProfile_DistanceThreshold", "`DistanceThresholdCm` BETWEEN 25 AND 45");
            });
            e.Property(x => x.Name).HasMaxLength(50);
            e.Property(x => x.WeekdayLimitMinutes).HasDefaultValue(ChildProfile.DefaultWeekdayLimitMinutes);
            e.Property(x => x.WeekendLimitMinutes).HasDefaultValue(ChildProfile.DefaultWeekendLimitMinutes);
            e.Property(x => x.BreakIntervalMinutes).HasDefaultValue(ChildProfile.DefaultBreakIntervalMinutes);
            e.Property(x => x.DistanceThresholdCm).HasDefaultValue(ChildProfile.DefaultDistanceThresholdCm);
            e.HasOne(x => x.Parent).WithMany(p => p.Children)
                .HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Cascade);
        });

        // 3.4 PairingCode
        modelBuilder.Entity<PairingCode>(e =>
        {
            e.ToTable("PairingCode");
            e.Property(x => x.Code).HasMaxLength(6).IsFixedLength();
            e.HasIndex(x => x.Code);
            e.HasOne(x => x.Child).WithMany(c => c.PairingCodes)
                .HasForeignKey(x => x.ChildId).OnDelete(DeleteBehavior.Cascade);
        });

        // 3.5 Device
        modelBuilder.Entity<Device>(e =>
        {
            e.ToTable("Device");
            e.Property(x => x.DeviceName).HasMaxLength(100);
            e.HasOne(x => x.Child).WithMany(c => c.Devices)
                .HasForeignKey(x => x.ChildId).OnDelete(DeleteBehavior.Cascade);
        });

        // 3.6 AllowedVideo
        modelBuilder.Entity<AllowedVideo>(e =>
        {
            e.ToTable("AllowedVideo");
            e.Property(x => x.YoutubeVideoId).HasMaxLength(20);
            e.Property(x => x.Title).HasMaxLength(255);
            e.Property(x => x.ChannelTitle).HasMaxLength(255);
            e.Property(x => x.ThumbnailUrl).HasMaxLength(500);
            // BR2.2: một video không trùng trong danh sách của cùng một trẻ.
            e.HasIndex(x => new { x.ChildId, x.YoutubeVideoId }).IsUnique();
            e.HasOne(x => x.Child).WithMany(c => c.Videos)
                .HasForeignKey(x => x.ChildId).OnDelete(DeleteBehavior.Cascade);
        });

        // 3.7 WatchSession
        modelBuilder.Entity<WatchSession>(e =>
        {
            e.ToTable("WatchSession");
            e.Property(x => x.ClientSessionId).HasColumnType("char(36)");
            e.HasIndex(x => x.ClientSessionId).IsUnique();
            e.Property(x => x.AvgDistanceCm).HasPrecision(5, 1);
            e.HasIndex(x => new { x.ChildId, x.StartAt });
            e.HasOne(x => x.Child).WithMany(c => c.Sessions)
                .HasForeignKey(x => x.ChildId).OnDelete(DeleteBehavior.Cascade);
            // Gỡ máy: giữ lịch sử xem, chỉ đặt DeviceId = NULL.
            e.HasOne(x => x.Device).WithMany()
                .HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.SetNull);
            // Video chỉ bị xóa mềm nên thực tế không xóa dòng; Cascade để xóa hồ sơ trẻ
            // (xóa cả video lẫn phiên) không bị MySQL chặn giữa chừng.
            e.HasOne(x => x.AllowedVideo).WithMany()
                .HasForeignKey(x => x.AllowedVideoId).OnDelete(DeleteBehavior.Cascade);
        });

        // 3.8 AlertEvent – Type lưu dạng chữ ("TooClose"…) thay vì số.
        modelBuilder.Entity<AlertEvent>(e =>
        {
            e.ToTable("AlertEvent");
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.DistanceCm).HasPrecision(5, 1);
            e.HasIndex(x => new { x.SessionId, x.OccurredAt });
            e.HasOne(x => x.Session).WithMany(s => s.Alerts)
                .HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
        });

        // 3.9 TimeExtension
        modelBuilder.Entity<TimeExtension>(e =>
        {
            e.ToTable("TimeExtension", t =>
                t.HasCheckConstraint("CK_TimeExtension_Minutes", "`Minutes` IN (15, 30, 60)"));
            // Driver MySql.EntityFrameworkCore ghi được DateOnly nhưng ĐỌC ra lỗi (trả DateTime).
            // Bộ chuyển đổi: trong code vẫn là DateOnly, khi nói chuyện với MySQL thì dùng DateTime;
            // cột vẫn là DATE như thiết kế, không đổi cấu trúc CSDL.
            e.Property(x => x.Date).HasColumnType("date").HasConversion(
                d => d.ToDateTime(TimeOnly.MinValue),
                dt => DateOnly.FromDateTime(dt));
            e.HasIndex(x => new { x.ChildId, x.Date });
            e.HasOne(x => x.Child).WithMany(c => c.TimeExtensions)
                .HasForeignKey(x => x.ChildId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
