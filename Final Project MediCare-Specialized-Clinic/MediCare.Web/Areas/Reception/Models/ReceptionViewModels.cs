using FluentValidation;
using MediCare.Application.Common;
using MediCare.Domain.Enums;

namespace MediCare.Web.Areas.Reception.Models;

public class QuickBookVm
{
    public int DoctorId { get; set; }
    public int ServiceId { get; set; }
    public DateOnly SelectedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateTime? StartAt { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public string? ChronicConditions { get; set; }
    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public decimal? BloodSugar { get; set; }
    public decimal? TemperatureC { get; set; }
    public bool ImmediateCheckIn { get; set; } = true;
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public string? Note { get; set; }
}

public class EditPatientVm
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public string? BloodType { get; set; }
    public string? ChronicConditions { get; set; }
}

public class QuickBookVmValidator : AbstractValidator<QuickBookVm>
{
    public QuickBookVmValidator()
    {
        RuleFor(x => x.DoctorId).GreaterThan(0).WithMessage("يجب اختيار الطبيب.");
        RuleFor(x => x.ServiceId).GreaterThan(0).WithMessage("يجب اختيار الخدمة.");
        RuleFor(x => x.StartAt).NotNull().WithMessage("يجب تحديد وقت الموعد.");
        RuleFor(x => x.PatientName).NotEmpty().MaximumLength(200).WithMessage("اسم المريض مطلوب.");
        RuleFor(x => x.Phone).NotEmpty().Must(PhoneNormalizer.IsValidEgyptian).WithMessage("رقم موبايل مصري غير صحيح.");
        RuleFor(x => x.Age)
            .InclusiveBetween(0, 120)
            .When(x => x.Age.HasValue)
            .WithMessage("السن يجب أن يكون بين 0 و 120.");
        RuleFor(x => x.Gender)
            .Must(g => g is "Male" or "Female" or "ذكر" or "أنثى")
            .When(x => !string.IsNullOrWhiteSpace(x.Gender))
            .WithMessage("النوع يجب أن يكون ذكر أو أنثى.");
        RuleFor(x => x.ChronicConditions)
            .MaximumLength(500)
            .WithMessage("الأمراض المزمنة يجب ألا تتجاوز 500 حرف.");
        RuleFor(x => x.BloodPressureSystolic)
            .InclusiveBetween(40, 300)
            .When(x => x.BloodPressureSystolic.HasValue)
            .WithMessage("ضغط الدم الانقباضي يجب أن يكون بين 40 و 300.");
        RuleFor(x => x.BloodPressureDiastolic)
            .InclusiveBetween(20, 200)
            .When(x => x.BloodPressureDiastolic.HasValue)
            .WithMessage("ضغط الدم الانبساطي يجب أن يكون بين 20 و 200.");
        RuleFor(x => x.BloodSugar)
            .InclusiveBetween(20m, 1000m)
            .When(x => x.BloodSugar.HasValue)
            .WithMessage("قياس السكر يجب أن يكون بين 20 و 1000.");
        RuleFor(x => x.TemperatureC)
            .InclusiveBetween(30m, 45m)
            .When(x => x.TemperatureC.HasValue)
            .WithMessage("درجة الحرارة يجب أن تكون بين 30 و 45 درجة.");
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0).WithMessage("المبلغ المدفوع لا يمكن أن يكون سالباً.");
        RuleFor(x => x.Method).IsInEnum().WithMessage("طريقة الدفع غير صحيحة.");
        RuleFor(x => x.Note).MaximumLength(500).WithMessage("الملاحظة يجب ألا تتجاوز 500 حرف.");
    }
}
