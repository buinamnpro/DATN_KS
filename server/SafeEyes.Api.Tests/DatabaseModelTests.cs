using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;

namespace SafeEyes.Api.Tests;

/// <summary>
/// Kiểm tra mô hình EF Core khớp thiết kế CSDL (docs/specs/01-thiet-ke-csdl.md).
/// Dùng đúng provider MySQL nhưng KHÔNG kết nối: chỉ đọc mô hình và sinh câu lệnh CREATE TABLE.
/// </summary>
public class DatabaseModelTests
{
    private static AppDbContext CreateContext() => new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseMySQL("Server=unused;Database=unused;User=unused;Password=unused;")
            .Options);

    private static IModel DesignModel(AppDbContext db) => db.GetService<IDesignTimeModel>().Model;

    [Fact]
    public void Model_HasExactlyNineTables_WithDesignNames()
    {
        using var db = CreateContext();

        var tables = DesignModel(db).GetEntityTypes().Select(t => t.GetTableName()!).Order().ToArray();

        Assert.Equal(
            ["AlertEvent", "AllowedVideo", "ChildProfile", "Device", "PairingCode",
             "ParentAccount", "ParentDevice", "TimeExtension", "WatchSession"],
            tables);
    }

    [Theory]
    [InlineData(typeof(ParentAccount), nameof(ParentAccount.Email))]
    [InlineData(typeof(ParentDevice), nameof(ParentDevice.FcmToken))]
    [InlineData(typeof(WatchSession), nameof(WatchSession.ClientSessionId))]
    [InlineData(typeof(AllowedVideo), nameof(AllowedVideo.ChildId), nameof(AllowedVideo.YoutubeVideoId))]
    public void Model_HasUniqueIndex(Type entity, params string[] columns)
    {
        using var db = CreateContext();

        var indexes = DesignModel(db).FindEntityType(entity)!.GetIndexes();

        Assert.Contains(indexes, i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(columns));
    }

    [Fact]
    public void RemovingDevice_KeepsWatchHistory()
    {
        // Thiết kế mục 4: gỡ máy thì WatchSession.DeviceId → NULL, không xóa phiên xem.
        using var db = CreateContext();

        var fk = DesignModel(db).FindEntityType(typeof(WatchSession))!
            .GetForeignKeys().Single(f => f.PrincipalEntityType.ClrType == typeof(Device));

        Assert.Equal(DeleteBehavior.SetNull, fk.DeleteBehavior);
        Assert.False(fk.IsRequired);
    }

    [Fact]
    public void DeletingChild_CascadesToAllChildOwnedTables()
    {
        // Thiết kế mục 4 / Q1-6: xóa hồ sơ trẻ thì xóa hết dữ liệu của trẻ.
        using var db = CreateContext();

        var cascaded = DesignModel(db).GetEntityTypes()
            .SelectMany(t => t.GetForeignKeys())
            .Where(f => f.PrincipalEntityType.ClrType == typeof(ChildProfile)
                        && f.DeleteBehavior == DeleteBehavior.Cascade)
            .Select(f => f.DeclaringEntityType.ClrType.Name)
            .Order().ToArray();

        Assert.Equal(["AllowedVideo", "Device", "PairingCode", "TimeExtension", "WatchSession"], cascaded);
    }

    [Fact]
    public void CreateScript_MatchesDataDictionaryTypes()
    {
        using var db = CreateContext();

        var sql = db.Database.GenerateCreateScript();

        // Một số kiểu cột quan trọng trong từ điển dữ liệu (mục 3).
        Assert.Contains("`Email` varchar(255) NOT NULL", sql);
        Assert.Contains("`PinHash` varchar(100) NULL", sql);
        Assert.Contains("`BirthYear` smallint NOT NULL", sql);
        Assert.Contains("`Code` char(6) NOT NULL", sql);
        Assert.Contains("`ClientSessionId` char(36) NOT NULL", sql);
        Assert.Contains("`AvgDistanceCm` decimal(5,1) NULL", sql);
        Assert.Contains("`Type` varchar(20) NOT NULL", sql);
        Assert.Contains("`Date` date NOT NULL", sql);
        Assert.Contains("`CreatedAt` datetime NOT NULL", sql);
        Assert.Contains("`WeekdayLimitMinutes` int NOT NULL DEFAULT 60", sql);
        // CSDL tự chặn giá trị ngoài khoảng cho phép.
        Assert.Contains("CHECK (`DistanceThresholdCm` BETWEEN 25 AND 45)", sql);
        Assert.Contains("CHECK (`Minutes` IN (15, 30, 60))", sql);
    }

    [Fact]
    public void AlertType_IsStoredAsText()
    {
        using var db = CreateContext();

        // Bộ chuyển đổi enum → chuỗi nằm trong "type mapping" của mô hình lúc chạy.
        var property = db.Model.FindEntityType(typeof(AlertEvent))!.FindProperty(nameof(AlertEvent.Type))!;

        Assert.Equal(typeof(string), property.GetTypeMapping().Converter!.ProviderClrType);
    }
}
