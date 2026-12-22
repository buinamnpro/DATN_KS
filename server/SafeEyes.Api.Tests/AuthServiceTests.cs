using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SafeEyes.Api.Auth;
using SafeEyes.Api.Data;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

/// <summary>Unit test cho AuthService (UC1.1, UC1.2): CSDL trong bộ nhớ + đồng hồ giả.</summary>
public class AuthServiceTests
{
    private const string Password = "matkhau123";
    private readonly ManualClock _clock = new(new DateTimeOffset(2026, 12, 22, 8, 0, 0, TimeSpan.Zero));
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"auth-{Guid.NewGuid()}").Options);
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        var jwt = Options.Create(new JwtOptions
        {
            Issuer = "SafeEyes.Api", Audience = "SafeEyes.App", Key = TestApiFactory.TestJwtKey,
        });
        _service = new AuthService(_db, new JwtTokenService(jwt, _clock), _clock);
    }

    // ---------- Đăng ký (AC1) ----------

    [Fact]
    public async Task Register_StoresBcryptHash_NotPlainPassword()
    {
        var result = await _service.RegisterAsync("an@gmail.com", Password);

        Assert.Equal(AuthStatus.Success, result.Status);
        var account = await _db.ParentAccounts.SingleAsync();
        Assert.NotEqual(Password, account.PasswordHash);
        Assert.StartsWith("$2", account.PasswordHash); // tiền tố của chuỗi băm BCrypt
        Assert.True(BCrypt.Net.BCrypt.Verify(Password, account.PasswordHash));
    }

    [Fact]
    public async Task Register_SameEmailWithDifferentCase_IsRejected()
    {
        await _service.RegisterAsync("an@gmail.com", Password);

        var result = await _service.RegisterAsync("  AN@Gmail.com ", Password);

        Assert.Equal(AuthStatus.EmailTaken, result.Status);
        Assert.Equal(1, await _db.ParentAccounts.CountAsync());
    }

    // ---------- Đăng nhập (AC2) ----------

    [Fact]
    public async Task Login_CorrectPassword_ReturnsParentTokenValidFor30Days()
    {
        await _service.RegisterAsync("an@gmail.com", Password);

        var result = await _service.LoginAsync("an@gmail.com", Password);

        Assert.Equal(AuthStatus.Success, result.Status);
        Assert.Equal(_clock.Now.UtcDateTime.AddDays(30), result.Token!.ExpiresAt);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.Token.Token);
        var accountId = (await _db.ParentAccounts.SingleAsync()).Id;
        Assert.Equal(accountId.ToString(), jwt.Subject);
        Assert.Contains(jwt.Claims, c => c.Type == AppClaims.Role && c.Value == AppRoles.Parent);
    }

    [Fact]
    public async Task Login_WrongPasswordAndUnknownEmail_GiveSameAnswer()
    {
        await _service.RegisterAsync("an@gmail.com", Password);

        var wrongPassword = await _service.LoginAsync("an@gmail.com", "saimatkhau");
        var unknownEmail = await _service.LoginAsync("khongco@gmail.com", Password);

        // E2.1: không cho biết sai email hay sai mật khẩu.
        Assert.Equal(AuthStatus.InvalidCredentials, wrongPassword.Status);
        Assert.Equal(AuthStatus.InvalidCredentials, unknownEmail.Status);
    }

    [Fact]
    public async Task Login_FiveWrongInARow_LocksForFiveMinutes()
    {
        await _service.RegisterAsync("an@gmail.com", Password);

        for (var i = 1; i <= 4; i++)
        {
            Assert.Equal(AuthStatus.InvalidCredentials, (await _service.LoginAsync("an@gmail.com", "sai")).Status);
        }
        var fifth = await _service.LoginAsync("an@gmail.com", "sai");

        Assert.Equal(AuthStatus.LockedOut, fifth.Status);
        Assert.Equal(_clock.Now.UtcDateTime.AddMinutes(5), fifth.LockedUntil);

        // Đang khóa: mật khẩu đúng cũng bị từ chối.
        _clock.Advance(TimeSpan.FromMinutes(4));
        Assert.Equal(AuthStatus.LockedOut, (await _service.LoginAsync("an@gmail.com", Password)).Status);

        // Hết 5 phút: đăng nhập lại được.
        _clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(AuthStatus.Success, (await _service.LoginAsync("an@gmail.com", Password)).Status);
    }

    [Fact]
    public async Task Login_SuccessResetsFailedCounter()
    {
        await _service.RegisterAsync("an@gmail.com", Password);

        for (var i = 0; i < 4; i++) await _service.LoginAsync("an@gmail.com", "sai");
        await _service.LoginAsync("an@gmail.com", Password);
        for (var i = 0; i < 4; i++) await _service.LoginAsync("an@gmail.com", "sai");

        // 4 + 4 lần sai nhưng không liên tiếp → chưa bị khóa.
        Assert.Equal(AuthStatus.Success, (await _service.LoginAsync("an@gmail.com", Password)).Status);
    }

    // ---------- Mã PIN (AC4) ----------

    private async Task<int> RegisterAsync()
    {
        await _service.RegisterAsync("an@gmail.com", Password);
        return (await _db.ParentAccounts.SingleAsync()).Id;
    }

    [Fact]
    public async Task SetPin_FirstTime_NoPasswordNeeded_StoresOnlyHash()
    {
        var id = await RegisterAsync();

        var result = await _service.SetPinAsync(id, "2580", currentPassword: null);

        Assert.Equal(SetPinStatus.Success, result.Status);
        var hash = (await _db.ParentAccounts.SingleAsync()).PinHash!;
        Assert.NotEqual("2580", hash);
        Assert.True(BCrypt.Net.BCrypt.Verify("2580", hash));
    }

    [Theory]
    [InlineData("1234", SetPinStatus.TooEasy)]
    [InlineData("0000", SetPinStatus.TooEasy)]
    [InlineData("12a4", SetPinStatus.InvalidFormat)]
    [InlineData("258", SetPinStatus.InvalidFormat)]
    public async Task SetPin_BadPin_IsRejected_AndNothingSaved(string pin, SetPinStatus expected)
    {
        var id = await RegisterAsync();

        var result = await _service.SetPinAsync(id, pin, null);

        Assert.Equal(expected, result.Status);
        Assert.Null((await _db.ParentAccounts.SingleAsync()).PinHash);
    }

    [Fact]
    public async Task ChangePin_RequiresCorrectAccountPassword()
    {
        var id = await RegisterAsync();
        await _service.SetPinAsync(id, "2580", null);

        Assert.Equal(SetPinStatus.PasswordRequired, (await _service.SetPinAsync(id, "1357", null)).Status);
        Assert.Equal(SetPinStatus.WrongPassword, (await _service.SetPinAsync(id, "1357", "sai")).Status);
        Assert.True(BCrypt.Net.BCrypt.Verify("2580", (await _db.ParentAccounts.SingleAsync()).PinHash!));

        Assert.Equal(SetPinStatus.Success, (await _service.SetPinAsync(id, "1357", Password)).Status);
        Assert.True(BCrypt.Net.BCrypt.Verify("1357", (await _db.ParentAccounts.SingleAsync()).PinHash!));
    }

    [Fact]
    public async Task ChangePin_WrongPasswordCountsTowardLockout()
    {
        // Đoán mật khẩu qua màn đổi PIN cũng bị khóa như khi đăng nhập.
        var id = await RegisterAsync();
        await _service.SetPinAsync(id, "2580", null);

        for (var i = 0; i < 4; i++) await _service.SetPinAsync(id, "1357", "sai");
        var fifth = await _service.SetPinAsync(id, "1357", "sai");

        Assert.Equal(SetPinStatus.LockedOut, fifth.Status);
        Assert.Equal(AuthStatus.LockedOut, (await _service.LoginAsync("an@gmail.com", Password)).Status);
    }
}
