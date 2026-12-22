using System.ComponentModel.DataAnnotations;

namespace SafeEyes.Api.Dtos;

/// <summary>
/// Dữ liệu đăng ký (UC1.1). Kiểm tra định dạng bằng thuộc tính [..]: sai thì ASP.NET Core
/// tự trả 400 kèm thông báo, chưa chạy vào service.
/// "Nhập lại mật khẩu" (E1.2) được app kiểm tra ngay dưới ô nhập, không cần gửi lên server.
/// </summary>
public record RegisterRequest(
    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email chưa đúng định dạng")]
    [MaxLength(255, ErrorMessage = "Email quá dài")]
    string Email,

    // BCrypt chỉ dùng 72 byte đầu của mật khẩu, nên giới hạn 72 ký tự.
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [MinLength(8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự")]
    [MaxLength(72, ErrorMessage = "Mật khẩu tối đa 72 ký tự")]
    string Password);

/// <summary>Dữ liệu đăng nhập (UC1.2).</summary>
public record LoginRequest(
    [Required(ErrorMessage = "Vui lòng nhập email")] string Email,
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")] string Password);

/// <summary>Trả về khi đăng ký / đăng nhập thành công. App lưu token để gọi các API sau.</summary>
public record AuthResponse(string Token, DateTime ExpiresAt);

/// <summary>
/// Đặt / đổi PIN (UC1.3). Đặt lần đầu không cần CurrentPassword; đổi PIN thì bắt buộc (Q1-4).
/// "Nhập lại PIN lần 2" (E3.1) do app kiểm tra.
/// </summary>
public record SetPinRequest(
    [Required(ErrorMessage = "Vui lòng nhập mã PIN")] string Pin,
    string? CurrentPassword);
