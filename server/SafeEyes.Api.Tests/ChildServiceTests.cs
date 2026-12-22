using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

/// <summary>Unit test ChildService (UC1.4): tuổi 4–12, mặc định cài đặt, chỉ đụng được con của mình.</summary>
public class ChildServiceTests
{
    // 22/12/2026 08:00 UTC = 15:00 giờ Việt Nam, năm 2026.
    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 12, 22, 8, 0, 0, TimeSpan.Zero));
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"child-{Guid.NewGuid()}").Options);
    private readonly ChildService _service;
    private readonly int _parentA;
    private readonly int _parentB;

    public ChildServiceTests()
    {
        _service = new ChildService(_db, _clock);
        _db.ParentAccounts.AddRange(
            new ParentAccount { Email = "a@gmail.com", PasswordHash = "x" },
            new ParentAccount { Email = "b@gmail.com", PasswordHash = "x" });
        _db.SaveChanges();
        _parentA = _db.ParentAccounts.Single(p => p.Email == "a@gmail.com").Id;
        _parentB = _db.ParentAccounts.Single(p => p.Email == "b@gmail.com").Id;
    }

    [Fact]
    public async Task Create_UsesDefaultSettings_AndTrimsName()
    {
        var result = await _service.CreateAsync(_parentA, "  Bé An ", 2019);

        Assert.Equal(ChildStatus.Success, result.Status);
        var child = await _db.ChildProfiles.SingleAsync();
        Assert.Equal("Bé An", child.Name);
        Assert.Equal((60, 90, 20, 30),
            (child.WeekdayLimitMinutes, child.WeekendLimitMinutes, child.BreakIntervalMinutes, child.DistanceThresholdCm));
    }

    [Theory]
    [InlineData(2022, true)]   // 4 tuổi – biên dưới
    [InlineData(2014, true)]   // 12 tuổi – biên trên
    [InlineData(2023, false)]  // 3 tuổi
    [InlineData(2013, false)]  // 13 tuổi
    [InlineData(2030, false)]  // năm tương lai
    public async Task Create_AgeMustBe4To12(int birthYear, bool allowed)
    {
        var result = await _service.CreateAsync(_parentA, "An", birthYear);

        Assert.Equal(allowed ? ChildStatus.Success : ChildStatus.InvalidAge, result.Status);
    }

    [Fact]
    public async Task Age_UsesVietnamYear_OnNewYearsEve()
    {
        // 31/12/2026 18:00 UTC đã là 01/01/2027 01:00 ở Việt Nam → trẻ sinh 2022 đã 5 tuổi, 2023 đã 4 tuổi.
        _clock.Advance(new DateTimeOffset(2026, 12, 31, 18, 0, 0, TimeSpan.Zero) - _clock.Now);

        Assert.Equal(ChildStatus.Success, (await _service.CreateAsync(_parentA, "An", 2023)).Status);
        Assert.Equal(ChildStatus.InvalidAge, (await _service.CreateAsync(_parentA, "Bình", 2014)).Status);
    }

    [Fact]
    public async Task List_ReturnsOnlyOwnChildren()
    {
        await _service.CreateAsync(_parentA, "An", 2019);
        await _service.CreateAsync(_parentB, "Bình", 2018);

        var list = await _service.ListAsync(_parentA);

        Assert.Equal(["An"], list.Select(c => c.Name));
    }

    [Fact]
    public async Task OtherParent_CannotUpdateOrDelete()
    {
        var child = (await _service.CreateAsync(_parentA, "An", 2019)).Child!;

        // BR1.5 / AC10: phụ huynh B thử sửa và xóa con của A.
        Assert.Equal(ChildStatus.NotFound, (await _service.UpdateAsync(_parentB, child.Id, "Bị đổi", 2019)).Status);
        Assert.Equal(ChildStatus.NotFound, await _service.DeleteAsync(_parentB, child.Id));

        var stored = await _db.ChildProfiles.SingleAsync();
        Assert.Equal("An", stored.Name);
    }

    [Fact]
    public async Task Update_And_Delete_ByOwner()
    {
        var child = (await _service.CreateAsync(_parentA, "An", 2019)).Child!;

        Assert.Equal(ChildStatus.Success, (await _service.UpdateAsync(_parentA, child.Id, "An An", 2018)).Status);
        Assert.Equal(ChildStatus.InvalidAge, (await _service.UpdateAsync(_parentA, child.Id, "An An", 2010)).Status);
        Assert.Equal(ChildStatus.Success, await _service.DeleteAsync(_parentA, child.Id));
        Assert.Empty(_db.ChildProfiles);
    }
}
