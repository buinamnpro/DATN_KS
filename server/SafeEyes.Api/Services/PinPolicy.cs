namespace SafeEyes.Api.Services;

/// <summary>
/// Quy tắc mã PIN phụ huynh (UC1.3, Q1-5): đúng 4 chữ số, không quá dễ đoán.
/// Tách riêng thành lớp tĩnh vì là logic thuần (không cần CSDL) → unit test rất gọn.
/// </summary>
public static class PinPolicy
{
    public const int Length = 4;

    /// <summary>Đúng 4 ký tự và đều là chữ số 0–9.</summary>
    public static bool IsWellFormed(string? pin) => pin is { Length: Length } && pin.All(char.IsAsciiDigit);

    /// <summary>
    /// PIN dễ đoán: 4 số giống nhau (0000, 7777) hoặc dãy tăng/giảm liên tiếp (1234, 4321, 6789).
    /// Trẻ thường thử các mã này đầu tiên.
    /// </summary>
    public static bool IsTooEasy(string pin)
    {
        var d = pin.Select(c => c - '0').ToArray();
        var allSame = d.All(x => x == d[0]);
        var ascending = Enumerable.Range(1, d.Length - 1).All(i => d[i] == d[i - 1] + 1);
        var descending = Enumerable.Range(1, d.Length - 1).All(i => d[i] == d[i - 1] - 1);
        return allSame || ascending || descending;
    }
}
