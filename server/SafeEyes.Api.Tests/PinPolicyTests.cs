using SafeEyes.Api.Services;

namespace SafeEyes.Api.Tests;

public class PinPolicyTests
{
    [Theory]
    [InlineData("2580", true)]
    [InlineData("0000", true)]
    [InlineData("123", false)]    // thiếu số
    [InlineData("12345", false)]  // thừa số
    [InlineData("12a4", false)]   // có chữ
    [InlineData("١٢٣٤", false)]   // chữ số Ả Rập: không phải 0–9
    [InlineData(null, false)]
    public void IsWellFormed_OnlyFourAsciiDigits(string? pin, bool expected)
        => Assert.Equal(expected, PinPolicy.IsWellFormed(pin));

    [Theory]
    [InlineData("0000")]
    [InlineData("7777")]
    [InlineData("1234")]
    [InlineData("6789")]
    [InlineData("4321")]
    [InlineData("3210")]
    public void IsTooEasy_RejectsRepeatsAndSequences(string pin)
        => Assert.True(PinPolicy.IsTooEasy(pin));

    [Theory]
    [InlineData("2580")]
    [InlineData("1235")]
    [InlineData("9012")] // không tính vòng 9→0
    [InlineData("1122")]
    public void IsTooEasy_AcceptsOtherPins(string pin)
        => Assert.False(PinPolicy.IsTooEasy(pin));
}
