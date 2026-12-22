namespace SafeEyes.Api.Data.Entities;

/// <summary>Tài khoản phụ huynh (UC1). Bảng 3.1 trong thiết kế CSDL.</summary>
public class ParentAccount
{
    public int Id { get; set; }
    public required string Email { get; set; }
    /// <summary>Mật khẩu đã băm BCrypt, không bao giờ lưu mật khẩu gốc.</summary>
    public required string PasswordHash { get; set; }
    /// <summary>PIN 4 số đã băm BCrypt; null khi chưa đặt PIN.</summary>
    public string? PinHash { get; set; }
    /// <summary>Số lần sai mật khẩu liên tiếp (Q1-3).</summary>
    public int FailedLoginCount { get; set; }
    /// <summary>Bị khóa đăng nhập đến thời điểm này (UTC).</summary>
    public DateTime? LockoutUntil { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<ParentDevice> Devices { get; set; } = [];
    public List<ChildProfile> Children { get; set; } = [];
}
