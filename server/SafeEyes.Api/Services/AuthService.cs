using Microsoft.EntityFrameworkCore;
using SafeEyes.Api.Auth;
using SafeEyes.Api.Data;
using SafeEyes.Api.Data.Entities;

namespace SafeEyes.Api.Services;

/// <summary>Kết quả đăng ký / đăng nhập. Controller dựa vào Status để chọn mã HTTP.</summary>
public enum AuthStatus
{
    Success,
    /// <summary>E1.1: email đã có tài khoản.</summary>
    EmailTaken,
    /// <summary>E2.1: sai email hoặc mật khẩu (không nói rõ sai phần nào).</summary>
    InvalidCredentials,
    /// <summary>E2.2: đang bị khóa do sai 5 lần liên tiếp.</summary>
    LockedOut,
}

public record AuthResult(AuthStatus Status, IssuedToken? Token = null, DateTime? LockedUntil = null);

/// <summary>Kết quả đặt / đổi PIN (UC1.3).</summary>
public enum SetPinStatus
{
    Success,
    /// <summary>PIN không phải đúng 4 chữ số.</summary>
    InvalidFormat,
    /// <summary>E3.2: PIN quá dễ đoán.</summary>
    TooEasy,
    /// <summary>Đã có PIN mà không gửi mật khẩu tài khoản.</summary>
    PasswordRequired,
    /// <summary>Mật khẩu tài khoản sai.</summary>
    WrongPassword,
    /// <summary>Sai mật khẩu quá 5 lần liên tiếp (dùng chung bộ đếm với đăng nhập).</summary>
    LockedOut,
    /// <summary>Không tìm thấy tài khoản trong token.</summary>
    AccountNotFound,
}

public record SetPinResult(SetPinStatus Status, DateTime? LockedUntil = null);

public interface IAuthService
{
    /// <summary>UC1.1: tạo tài khoản và đăng nhập luôn.</summary>
    Task<AuthResult> RegisterAsync(string email, string password, CancellationToken ct = default);

    /// <summary>UC1.2: đăng nhập, sai 5 lần liên tiếp thì khóa 5 phút.</summary>
    Task<AuthResult> LoginAsync(string email, string password, CancellationToken ct = default);

    /// <summary>
    /// UC1.3: đặt PIN lần đầu (không cần mật khẩu) hoặc đổi PIN (phải kèm mật khẩu tài khoản, Q1-4).
    /// </summary>
    Task<SetPinResult> SetPinAsync(int parentId, string pin, string? currentPassword, CancellationToken ct = default);
}

public class AuthService(AppDbContext db, ITokenService tokens, TimeProvider clock) : IAuthService
{
    // Q1-3: sai 5 lần liên tiếp → khóa 5 phút.
    public const int MaxFailedLogins = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);

    // Bản băm giả, dùng khi email không tồn tại (xem LoginAsync).
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("dummy-password-for-timing");

    public async Task<AuthResult> RegisterAsync(string email, string password, CancellationToken ct = default)
    {
        var normalized = NormalizeEmail(email);
        if (await db.ParentAccounts.AnyAsync(a => a.Email == normalized, ct))
        {
            return new AuthResult(AuthStatus.EmailTaken);
        }

        var account = new ParentAccount
        {
            Email = normalized,
            // BR1.2: chỉ lưu chuỗi băm BCrypt (có sẵn "muối" ngẫu nhiên), không lưu mật khẩu gốc.
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            CreatedAt = Now(),
        };
        db.ParentAccounts.Add(account);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Hai người đăng ký cùng email cùng lúc: chỉ mục UNIQUE của MySQL chặn người thứ hai.
            return new AuthResult(AuthStatus.EmailTaken);
        }

        return new AuthResult(AuthStatus.Success, tokens.CreateParentToken(account.Id));
    }

    public async Task<AuthResult> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var normalized = NormalizeEmail(email);
        var account = await db.ParentAccounts.SingleOrDefaultAsync(a => a.Email == normalized, ct);

        if (account is null)
        {
            // Vẫn chạy BCrypt một lần để thời gian phản hồi giống hệt khi email tồn tại,
            // kẻ xấu không đo thời gian để dò xem email nào đã đăng ký.
            BCrypt.Net.BCrypt.Verify(password, DummyHash);
            return new AuthResult(AuthStatus.InvalidCredentials);
        }

        return await CheckPasswordAsync(account, password, ct) switch
        {
            PasswordCheck.Correct => new AuthResult(AuthStatus.Success, tokens.CreateParentToken(account.Id)),
            PasswordCheck.Wrong => new AuthResult(AuthStatus.InvalidCredentials),
            _ => new AuthResult(AuthStatus.LockedOut, LockedUntil: account.LockoutUntil),
        };
    }

    public async Task<SetPinResult> SetPinAsync(int parentId, string pin, string? currentPassword, CancellationToken ct = default)
    {
        if (!PinPolicy.IsWellFormed(pin)) return new SetPinResult(SetPinStatus.InvalidFormat);
        if (PinPolicy.IsTooEasy(pin)) return new SetPinResult(SetPinStatus.TooEasy);

        var account = await db.ParentAccounts.FindAsync([parentId], ct);
        if (account is null) return new SetPinResult(SetPinStatus.AccountNotFound);

        // Đặt lần đầu (ngay sau đăng ký) thì chưa có PIN, không cần mật khẩu.
        // Đổi PIN thì phải nhập mật khẩu tài khoản, để người cầm máy phụ huynh đang mở sẵn
        // (ví dụ trẻ) không tự đổi được PIN.
        if (account.PinHash is not null)
        {
            if (string.IsNullOrEmpty(currentPassword)) return new SetPinResult(SetPinStatus.PasswordRequired);

            var check = await CheckPasswordAsync(account, currentPassword, ct);
            if (check == PasswordCheck.Wrong) return new SetPinResult(SetPinStatus.WrongPassword);
            if (check == PasswordCheck.LockedOut) return new SetPinResult(SetPinStatus.LockedOut, account.LockoutUntil);
        }

        // BR1.2: PIN cũng chỉ lưu dạng băm BCrypt. Máy trẻ nhận bản băm này để tự kiểm tra (Q3-6).
        account.PinHash = BCrypt.Net.BCrypt.HashPassword(pin);
        await db.SaveChangesAsync(ct);
        return new SetPinResult(SetPinStatus.Success);
    }

    private enum PasswordCheck { Correct, Wrong, LockedOut }

    /// <summary>
    /// Kiểm tra mật khẩu kèm luật khóa (Q1-3): đang khóa thì từ chối luôn; sai lần thứ 5 liên tiếp
    /// thì khóa 5 phút; đúng thì đếm lại từ 0. Dùng chung cho đăng nhập và đổi PIN.
    /// </summary>
    private async Task<PasswordCheck> CheckPasswordAsync(ParentAccount account, string password, CancellationToken ct)
    {
        var now = Now();
        if (account.LockoutUntil > now)
        {
            // Đang bị khóa: không kiểm tra mật khẩu, kể cả mật khẩu đúng.
            return PasswordCheck.LockedOut;
        }

        if (!BCrypt.Net.BCrypt.Verify(password, account.PasswordHash))
        {
            account.FailedLoginCount++;
            var locked = account.FailedLoginCount >= MaxFailedLogins;
            if (locked)
            {
                // Lần sai thứ 5: khóa và đếm lại từ 0 cho lượt sau khi hết khóa.
                account.LockoutUntil = now + LockoutDuration;
                account.FailedLoginCount = 0;
            }
            await db.SaveChangesAsync(ct);
            return locked ? PasswordCheck.LockedOut : PasswordCheck.Wrong;
        }

        // Đúng mật khẩu: xóa bộ đếm sai ("liên tiếp" nghĩa là đúng một lần thì tính lại từ đầu).
        account.FailedLoginCount = 0;
        account.LockoutUntil = null;
        await db.SaveChangesAsync(ct);
        return PasswordCheck.Correct;
    }

    /// <summary>Bỏ khoảng trắng, viết thường: "An@Gmail.com " và "an@gmail.com" là một tài khoản.</summary>
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private DateTime Now() => clock.UtcNowToSecond();
}
