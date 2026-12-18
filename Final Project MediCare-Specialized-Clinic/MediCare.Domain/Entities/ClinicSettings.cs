using MediCare.Domain.Enums;

namespace MediCare.Domain.Entities;

public class ClinicSettings
{
    public int Id { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? WhatsAppPhoneNumberId { get; set; }
    public bool DepositEnabled { get; set; }
    public decimal DepositPercent { get; set; } = 25m;
    public string CashInstructions { get; set; } = "الدفع نقداً في مقر العيادة عند الحضور.";
    public string VodafoneCashInstructions { get; set; } = "حول مبلغ العربون على محفظة فودافون كاش رقم 01000000000 وأرسل صورة التحويل هنا.";
    public string InstaPayInstructions { get; set; } = "حول مبلغ العربون عبر إنستاباي إلى medicare@instapay وأرسل صورة التحويل هنا.";
    public string BankTransferInstructions { get; set; } = "حول مبلغ العربون على الحساب البنكي للعيادة وأرسل صورة الإيصال هنا.";
    public int CancelWindowHours { get; set; } = 12;
    public int PendingExpiryMinutes { get; set; } = 60;
    public string PublicSlug { get; set; } = string.Empty;
    public string? SeoTitle { get; set; }

    public string GetMethodInstructions(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => CashInstructions,
        PaymentMethod.VodafoneCash => VodafoneCashInstructions,
        PaymentMethod.InstaPay => InstaPayInstructions,
        PaymentMethod.BankTransfer => BankTransferInstructions,
        _ => CashInstructions
    };
}
