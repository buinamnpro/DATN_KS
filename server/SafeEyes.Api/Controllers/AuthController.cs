using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafeEyes.Api.Auth;
using SafeEyes.Api.Dtos;
using SafeEyes.Api.Services;

namespace SafeEyes.Api.Controllers;

/// <summary>
/// Dịch vụ Auth (SOA): đăng ký, đăng nhập, mã PIN phụ huynh.
/// Controller chỉ chuyển dữ liệu và chọn mã HTTP; mọi quy tắc nằm trong AuthService.
/// Lỗi trả theo chuẩn ProblemDetails (RFC 9457), "title" là câu tiếng Việt để app hiện thẳng.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService auth, TimeProvider clock) : ControllerBase
{
    /// <summary>UC1.1 – Đăng ký tài khoản phụ huynh, trả token luôn (đăng nhập ngay).</summary>
    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await auth.RegisterAsync(request.Email, request.Password, ct);
        return result.Status switch
        {
            AuthStatus.Success => StatusCode(StatusCodes.Status201Created, ToResponse(result)),
            AuthStatus.EmailTaken => Problem(title: "Email này đã được đăng ký", statusCode: StatusCodes.Status409Conflict),
            _ => throw new InvalidOperationException($"Trạng thái không mong đợi: {result.Status}"),
        };
    }

    /// <summary>UC1.2 – Đăng nhập. Sai 5 lần liên tiếp thì khóa 5 phút (trả 423).</summary>
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status423Locked)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await auth.LoginAsync(request.Email, request.Password, ct);
        return result.Status switch
        {
            AuthStatus.Success => Ok(ToResponse(result)),
            AuthStatus.InvalidCredentials => Problem(title: "Email hoặc mật khẩu chưa đúng", statusCode: StatusCodes.Status401Unauthorized),
            AuthStatus.LockedOut => Problem(
                title: $"Tài khoản tạm khóa, thử lại sau {MinutesLeft(result.LockedUntil!.Value)} phút",
                statusCode: StatusCodes.Status423Locked),
            _ => throw new InvalidOperationException($"Trạng thái không mong đợi: {result.Status}"),
        };
    }

    /// <summary>
    /// UC1.3 – Đặt PIN lần đầu, hoặc đổi PIN (phải kèm mật khẩu tài khoản).
    /// Chỉ token phụ huynh gọi được; không có token → 401 (AC3), token máy trẻ → 403 (AC11).
    /// </summary>
    [HttpPut("pin")]
    [Authorize(Roles = AppRoles.Parent)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status423Locked)]
    public async Task<IActionResult> SetPin(SetPinRequest request, CancellationToken ct)
    {
        var result = await auth.SetPinAsync(User.GetParentId(), request.Pin, request.CurrentPassword, ct);
        return result.Status switch
        {
            SetPinStatus.Success => NoContent(),
            SetPinStatus.InvalidFormat => Problem(title: "Mã PIN phải gồm đúng 4 chữ số", statusCode: StatusCodes.Status400BadRequest),
            SetPinStatus.TooEasy => Problem(title: "Mã PIN quá dễ đoán, hãy chọn mã khác", statusCode: StatusCodes.Status400BadRequest),
            SetPinStatus.PasswordRequired => Problem(title: "Vui lòng nhập mật khẩu tài khoản để đổi mã PIN", statusCode: StatusCodes.Status400BadRequest),
            // 403 chứ không phải 401: 401 nghĩa là token hỏng, app sẽ tự đăng xuất (A2.1).
            SetPinStatus.WrongPassword => Problem(title: "Mật khẩu tài khoản chưa đúng", statusCode: StatusCodes.Status403Forbidden),
            SetPinStatus.LockedOut => Problem(
                title: $"Tài khoản tạm khóa, thử lại sau {MinutesLeft(result.LockedUntil!.Value)} phút",
                statusCode: StatusCodes.Status423Locked),
            // Token hợp lệ nhưng tài khoản không còn: coi như token không còn giá trị.
            SetPinStatus.AccountNotFound => Unauthorized(),
            _ => throw new InvalidOperationException($"Trạng thái không mong đợi: {result.Status}"),
        };
    }

    private static AuthResponse ToResponse(AuthResult result) => new(result.Token!.Token, result.Token.ExpiresAt);

    // Làm tròn lên: còn 4 phút 10 giây thì báo "5 phút", không bao giờ báo "0 phút".
    private int MinutesLeft(DateTime lockedUntil)
        => Math.Max(1, (int)Math.Ceiling((lockedUntil - clock.GetUtcNow().UtcDateTime).TotalMinutes));
}
