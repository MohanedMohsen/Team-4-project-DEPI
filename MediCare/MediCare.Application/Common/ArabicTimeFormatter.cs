using System.Globalization;

namespace MediCare.Application.Common;

public static class ArabicTimeFormatter
{
    public static string FormatTime(DateTime dateTime)
        => FormatTime(TimeOnly.FromDateTime(dateTime));

    public static string FormatTime(DateTime? dateTime, string fallback = "-")
        => dateTime.HasValue ? FormatTime(dateTime.Value) : fallback;

    public static string FormatTime(TimeOnly time)
    {
        var meridiem = time.Hour < 12 ? "ص" : "م";
        var hour12 = time.Hour % 12;
        if (hour12 == 0) hour12 = 12;
        return $"{hour12}:{time.Minute:D2} {meridiem}";
    }

    public static string FormatTime(TimeOnly? time, string fallback = "-")
        => time.HasValue ? FormatTime(time.Value) : fallback;

    public static string FormatDateTime(DateTime dateTime, string dateFormat = "yyyy/MM/dd")
        => $"{dateTime.ToString(dateFormat, CultureInfo.InvariantCulture)} {FormatTime(dateTime)}";

    public static string FormatDateTime(DateTime? dateTime, string dateFormat = "yyyy/MM/dd", string fallback = "-")
        => dateTime.HasValue ? FormatDateTime(dateTime.Value, dateFormat) : fallback;
}
