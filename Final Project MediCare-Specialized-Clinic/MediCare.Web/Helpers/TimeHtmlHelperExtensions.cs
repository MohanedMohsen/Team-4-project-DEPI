using MediCare.Application.Common;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.Helpers;

public static class TimeHtmlHelperExtensions
{
    public static IHtmlContent FormatTime12(this IHtmlHelper html, DateTime dateTime)
        => new HtmlString(ArabicTimeFormatter.FormatTime(dateTime));

    public static IHtmlContent FormatTime12(this IHtmlHelper html, DateTime? dateTime, string fallback = "-")
        => new HtmlString(ArabicTimeFormatter.FormatTime(dateTime, fallback));

    public static IHtmlContent FormatTime12(this IHtmlHelper html, TimeOnly time)
        => new HtmlString(ArabicTimeFormatter.FormatTime(time));

    public static IHtmlContent FormatTime12(this IHtmlHelper html, TimeOnly? time, string fallback = "-")
        => new HtmlString(ArabicTimeFormatter.FormatTime(time, fallback));

    public static IHtmlContent FormatDateTime12(this IHtmlHelper html, DateTime dateTime, string dateFormat = "yyyy/MM/dd")
        => new HtmlString(ArabicTimeFormatter.FormatDateTime(dateTime, dateFormat));

    public static IHtmlContent FormatDateTime12(this IHtmlHelper html, DateTime? dateTime, string dateFormat = "yyyy/MM/dd", string fallback = "-")
        => new HtmlString(ArabicTimeFormatter.FormatDateTime(dateTime, dateFormat, fallback));
}
