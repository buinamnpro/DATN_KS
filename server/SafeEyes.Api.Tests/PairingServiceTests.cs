using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SafeEyes.Api.Auth;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

/// <summary>Unit test mã ghép đôi (UC1.5, UC1.6, AC7): hạn 10 phút, dùng 1 lần, sai 5 lần chờ 1 phút.</summary>
public class PairingServiceTests
{
    private const string Ip = "192.168.1.20";
    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 12, 22, 8, 0, 0, TimeSpan.Zero));
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"pair-{Guid.NewGuid()}").Options);
    private readonly PairingService _service;
    private readonly int _parentA, _parentB, _childA, _childA2;

    public PairingServiceTests()
    {
        var jwt = Options.Create(new JwtOptions { Issuer = "i", Audience = "a", Key = TestApiFactory.TestJwtKey });
        _service = new PairingService(_db, new JwtTokenService(jwt, _clock), new PairingAttemptLimiter(_clock), _clock);

        var a = new ParentAccount { Email = "a@gmail.com", PasswordHash = "x" };
        var b = new ParentAccount { Email = "b@gmail.com", PasswordHash = "x" };
        var an = new ChildProfile { Name = "An", BirthYear = 2019, Parent = a };
        var binh = new ChildProfile { Name = "Bình", BirthYear = 2017, Parent = a };
        _db.AddRange(a, b, an, binh);
        _db.SaveChanges();
        (_parentA, _parentB, _childA, _childA2) = (a.Id, b.Id, an.Id, binh.Id);
    }

    private async Task<string> NewCodeAsync(int childId) => (await _service.CreateCodeAsync(_parentA, childId))!.Code;

    [Fact]
    public async Task CreateCode_SixDigits_ValidTenMinutes()
    {
        var code = await _service.CreateCodeAsync(_parentA, _childA);

        Assert.Matches("^[0-9]{6}$", code!.Code);
        Assert.Equal(_clock.Now.UtcDateTime.AddMinutes(10), code.ExpiresAt);
    }

    [Fact]
    public async Task CreateCode_ForOtherParentsChild_ReturnsNull()
        => Assert.Null(await _service.CreateCodeAsync(_parentB, _childA));

    [Fact]
    public async Task Pair_ValidCode_CreatesDeviceAndDeviceToken()
    {
        var code = await NewCodeAsync(_childA);

        var result = await _service.PairAsync(code, " OPPO CPH2363 ", null, Ip);

        Assert.Equal(PairStatus.Success, result.Status);
        Assert.Equal("An", result.Child!.Name);
        var device = await _db.Devices.SingleAsync();
        Assert.Equal((_childA, "OPPO CPH2363"), (device.ChildId, device.DeviceName));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.DeviceToken);
        Assert.Contains(jwt.Claims, c => c.Type == AppClaims.Role && c.Value == AppRoles.Device);
        Assert.Contains(jwt.Claims, c => c.Type == AppClaims.DeviceId && c.Value == device.Id.ToString());
        Assert.DoesNotContain(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Exp); // không hết hạn (Q1-2)
    }

    [Fact]
    public async Task Pair_CodeIsSingleUse()
    {
        var code = await NewCodeAsync(_childA);
        await _service.PairAsync(code, "Máy 1", null, Ip);

        var second = await _service.PairAsync(code, "Máy 2", null, Ip);

        Assert.Equal(PairStatus.InvalidCode, second.Status);
    }

    [Fact]
    public async Task Pair_AfterTenMinutes_IsRejected()
    {
        var code = await NewCodeAsync(_childA);

        _clock.Advance(TimeSpan.FromMinutes(10));

        Assert.Equal(PairStatus.InvalidCode, (await _service.PairAsync(code, "Máy", null, Ip)).Status);
    }

    [Fact]
    public async Task NewCode_InvalidatesOldCode()
    {
        var oldCode = await NewCodeAsync(_childA);
        var newCode = await NewCodeAsync(_childA);

        Assert.Equal(PairStatus.InvalidCode, (await _service.PairAsync(oldCode, "Máy", null, Ip)).Status);
        Assert.Equal(PairStatus.Success, (await _service.PairAsync(newCode, "Máy", null, Ip)).Status);
    }

    [Fact]
    public async Task FiveWrongCodes_BlocksOneMinute_EvenForCorrectCode()
    {
        var code = await NewCodeAsync(_childA);
        var wrong = code == "000000" ? "111111" : "000000";

        for (var i = 0; i < 4; i++) Assert.Equal(PairStatus.InvalidCode, (await _service.PairAsync(wrong, "M", null, Ip)).Status);
        Assert.Equal(PairStatus.TooManyAttempts, (await _service.PairAsync(wrong, "M", null, Ip)).Status);

        // Đang bị chặn: mã đúng cũng phải chờ; IP khác không bị ảnh hưởng.
        Assert.Equal(PairStatus.TooManyAttempts, (await _service.PairAsync(code, "M", null, Ip)).Status);

        _clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(PairStatus.Success, (await _service.PairAsync(code, "M", null, Ip)).Status);
    }

    [Fact]
    public async Task Pair_WithOldDeviceToken_ReplacesOldLink()
    {
        // E6.3: máy đang là máy của An, ghép lại sang Bình → chỉ còn một liên kết.
        var first = await _service.PairAsync(await NewCodeAsync(_childA), "OPPO", null, Ip);

        var second = await _service.PairAsync(await NewCodeAsync(_childA2), "OPPO", first.DeviceId, Ip);

        Assert.Equal(PairStatus.Success, second.Status);
        var device = await _db.Devices.SingleAsync();
        Assert.Equal(_childA2, device.ChildId);
    }
}

public class DeviceServiceTests
{
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"dev-{Guid.NewGuid()}").Options);

    [Fact]
    public async Task OnlyOwnerCanListAndRemove()
    {
        var a = new ParentAccount { Email = "a@gmail.com", PasswordHash = "x" };
        var b = new ParentAccount { Email = "b@gmail.com", PasswordHash = "x" };
        var an = new ChildProfile { Name = "An", BirthYear = 2019, Parent = a };
        var device = new Device { DeviceName = "OPPO", Child = an };
        _db.AddRange(a, b, an, device);
        await _db.SaveChangesAsync();
        var service = new DeviceService(_db);

        Assert.Null(await service.ListAsync(b.Id, an.Id));
        Assert.False(await service.RemoveAsync(b.Id, device.Id));
        Assert.Single((await service.ListAsync(a.Id, an.Id))!);

        Assert.True(await service.RemoveAsync(a.Id, device.Id));
        Assert.Empty(_db.Devices);
    }
}
