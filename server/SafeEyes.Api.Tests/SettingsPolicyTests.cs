using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

/// <summary>AC2 (UC4): phạm vi cài đặt BR4.1.</summary>
public class SettingsPolicyTests
{
    [Theory]
    [InlineData(60, 90, 20, 30)]     // mặc định
    [InlineData(15, 15, 10, 25)]     // biên dưới
    [InlineData(240, 240, 40, 45)]   // biên trên
    [InlineData(45, 120, 33, 37)]
    public void Validate_AcceptsValues(int weekday, int weekend, int brk, int threshold)
        => Assert.Null(SettingsPolicy.Validate(new ChildSettings(weekday, weekend, brk, threshold)));

    [Theory]
    [InlineData(0, 90, 20, 30)]
    [InlineData(255, 90, 20, 30)]
    [InlineData(50, 90, 20, 30)]     // không theo bước 15
    [InlineData(60, 10, 20, 30)]
    [InlineData(60, 91, 20, 30)]
    [InlineData(60, 90, 9, 30)]
    [InlineData(60, 90, 41, 30)]
    [InlineData(60, 90, 20, 24)]
    [InlineData(60, 90, 20, 46)]
    public void Validate_RejectsOutOfRange(int weekday, int weekend, int brk, int threshold)
        => Assert.NotNull(SettingsPolicy.Validate(new ChildSettings(weekday, weekend, brk, threshold)));
}
