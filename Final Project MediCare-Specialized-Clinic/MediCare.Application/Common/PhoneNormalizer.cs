using System.Text.RegularExpressions;

namespace MediCare.Application.Common;

public static partial class PhoneNormalizer
{
    [GeneratedRegex(@"^\+201[0125][0-9]{8}$")]
    private static partial Regex EgyptianMobileRegex();

    public static string NormalizeEgyptian(string rawPhone)
    {
        if (string.IsNullOrWhiteSpace(rawPhone))
            return string.Empty;

        var digits = new string(rawPhone.Where(char.IsDigit).ToArray());

        if (digits.StartsWith("0020") && digits.Length == 14)
            digits = digits[2..];
        else if (digits.StartsWith("01") && digits.Length == 11)
            digits = "2" + digits;
        else if (digits.StartsWith("1") && digits.Length == 10)
            digits = "20" + digits;

        return "+" + digits;
    }

    public static bool IsValidEgyptian(string rawPhone)
    {
        var normalized = NormalizeEgyptian(rawPhone);
        return EgyptianMobileRegex().IsMatch(normalized);
    }
}
