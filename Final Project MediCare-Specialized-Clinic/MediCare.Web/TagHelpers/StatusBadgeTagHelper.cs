using MediCare.Domain.Enums;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace MediCare.Web.TagHelpers;

[HtmlTargetElement("status-badge")]
public class StatusBadgeTagHelper : TagHelper
{
    public AppointmentStatus? AppointmentStatus { get; set; }
    public InvoiceStatus? InvoiceStatus { get; set; }
    public DepositStatus? DepositStatus { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        var (text, css) = ResolveDisplay();
        output.Attributes.SetAttribute("class", $"badge rounded-pill px-3 py-2 fw-semibold {css}");
        output.Content.SetContent(text);
    }

    private (string Text, string Css) ResolveDisplay()
    {
        if (AppointmentStatus.HasValue)
        {
            return AppointmentStatus.Value switch
            {
                Domain.Enums.AppointmentStatus.Pending => ("بانتظار التأكيد", "bg-warning-subtle text-warning-emphasis border border-warning-subtle"),
                Domain.Enums.AppointmentStatus.Confirmed => ("مؤكد", "bg-primary-subtle text-primary-emphasis border border-primary-subtle"),
                Domain.Enums.AppointmentStatus.CheckedIn => ("وصل العيادة", "bg-info-subtle text-info-emphasis border border-info-subtle"),
                Domain.Enums.AppointmentStatus.InProgress => ("داخل الكشف", "bg-success text-white"),
                Domain.Enums.AppointmentStatus.Completed => ("مكتمل", "bg-success-subtle text-success-emphasis border border-success-subtle"),
                Domain.Enums.AppointmentStatus.Cancelled => ("ملغي", "bg-danger-subtle text-danger-emphasis border border-danger-subtle"),
                _ => (AppointmentStatus.Value.ToString(), "bg-secondary")
            };
        }

        if (InvoiceStatus.HasValue)
        {
            return InvoiceStatus.Value switch
            {
                Domain.Enums.InvoiceStatus.Unpaid => ("غير مدفوعة", "bg-danger-subtle text-danger-emphasis"),
                Domain.Enums.InvoiceStatus.Partial => ("مدفوعة جزئياً", "bg-warning-subtle text-warning-emphasis"),
                Domain.Enums.InvoiceStatus.Paid => ("مدفوعة بالكامل", "bg-success-subtle text-success-emphasis"),
                _ => (InvoiceStatus.Value.ToString(), "bg-secondary")
            };
        }

        if (DepositStatus.HasValue)
        {
            return DepositStatus.Value switch
            {
                Domain.Enums.DepositStatus.NotRequired => ("غير مطلوب", "bg-light text-muted border"),
                Domain.Enums.DepositStatus.Pending => ("عربون معلق", "bg-warning-subtle text-warning-emphasis"),
                Domain.Enums.DepositStatus.Paid => ("عربون مدفوع", "bg-success-subtle text-success-emphasis"),
                Domain.Enums.DepositStatus.Waived => ("معفى", "bg-info-subtle text-info-emphasis"),
                _ => (DepositStatus.Value.ToString(), "bg-secondary")
            };
        }

        return ("-", "bg-secondary");
    }
}
