using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using SafeEyes.Api.Auth;
using SafeEyes.Api.Data;
using SafeEyes.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// --- Đăng ký dịch vụ (Dependency Injection) ---

builder.Services.AddControllers();

// Swagger: trang web liệt kê và gọi thử API, chỉ bật khi phát triển.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    // Nút "Authorize" trên Swagger: dán token nhận được khi đăng nhập để gọi thử API cần đăng nhập.
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Dán token (không cần chữ Bearer phía trước)",
    });
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = [],
    });
});

// Kết nối MySQL qua EF Core. Chuỗi kết nối thật nằm trong appsettings.Development.json
// (không đưa lên git), nên thiếu thì báo lỗi rõ ràng thay vì chạy với cấu hình sai.
var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Thiếu ConnectionStrings:Default. Hãy tạo appsettings.Development.json từ appsettings.Development.example.json.");
}
builder.Services.AddDbContext<AppDbContext>(options => options.UseMySQL(connectionString));

// --- Xác thực bằng JWT ---
// Đọc cấu hình "Jwt" và kiểm tra ngay khi khởi động: thiếu khóa hoặc khóa ngắn thì dừng,
// tránh chạy server với token ký bằng khóa yếu.
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
{
    throw new InvalidOperationException("Jwt:Key phải dài ít nhất 32 ký tự (đặt trong appsettings.Development.json).");
}
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Giữ nguyên tên claim ngắn ("sub", "role") thay vì đổi sang tên dài của .NET.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            // Token máy trẻ không có hạn dùng (Q1-2); token phụ huynh vẫn có "exp" 30 ngày và vẫn bị kiểm tra.
            RequireExpirationTime = false,
            NameClaimType = AppClaims.Subject,
            RoleClaimType = AppClaims.Role,
        };
        // Token máy trẻ: kiểm tra máy chưa bị gỡ (xem DeviceTokenValidator).
        options.Events = new JwtBearerEvents { OnTokenValidated = DeviceTokenValidator.OnTokenValidated };
    });
builder.Services.AddAuthorization();

// Đồng hồ hệ thống dạng dịch vụ: test thay bằng đồng hồ giả để thử "khóa 5 phút"
// mà không phải chờ thật.
builder.Services.AddSingleton(TimeProvider.System);

// Service đăng ký theo interface: controller chỉ biết interface,
// nên khi test có thể thay bằng bản giả mà không sửa controller.
builder.Services.AddScoped<IHealthService, HealthService>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IChildService, ChildService>();
builder.Services.AddScoped<IPairingService, PairingService>();
builder.Services.AddScoped<IDeviceService, DeviceService>();
builder.Services.AddScoped<IVideoService, VideoService>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<IWatchTimeService, WatchTimeService>();
builder.Services.AddScoped<IReportService, ReportService>();
// oEmbed của YouTube: HttpClient do .NET quản lý; chờ tối đa 5 giây (mục tiêu xem trước ≤ 3 giây).
builder.Services.AddHttpClient<IYoutubeOEmbedClient, YoutubeOEmbedClient>(c =>
{
    c.BaseAddress = new Uri("https://www.youtube.com/");
    c.Timeout = TimeSpan.FromSeconds(5);
});
// Singleton: bộ đếm sai mã phải sống suốt thời gian chạy server, dùng chung cho mọi request.
builder.Services.AddSingleton<IPairingAttemptLimiter, PairingAttemptLimiter>();

var app = builder.Build();

// --- Pipeline xử lý request ---

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
// Thứ tự quan trọng: xác định "ai đang gọi" (Authentication) trước, rồi mới xét "được làm gì" (Authorization).
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Để project test dùng được WebApplicationFactory<Program>.
public partial class Program;
