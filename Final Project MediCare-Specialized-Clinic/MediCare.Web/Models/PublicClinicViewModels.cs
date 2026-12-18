using FluentValidation;
using MediCare.Application.Common;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;

namespace MediCare.Web.Models;

public class PublicClinicLandingVm
{
    public ClinicSettings Settings { get; set; } = null!;
    public List<Service> Services { get; set; } = new();
    public List<Doctor> Doctors { get; set; } = new();
    public int CompletedVisitsCount { get; set; }
    public int AvgWaitMinutes { get; set; }
}

public class PublicBookVm
{
    public int DoctorId { get; set; }
    public int ServiceId { get; set; }
    public DateTime StartAt { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public PaymentMethod? DepositMethod { get; set; }
}

public class PublicBookVmValidator : AbstractValidator<PublicBookVm>
{
    public PublicBookVmValidator()
    {
        RuleFor(x => x.DoctorId).GreaterThan(0).WithMessage("يجب اختيار الطبيب.");
        RuleFor(x => x.ServiceId).GreaterThan(0).WithMessage("يجب اختيار الخدمة.");
        RuleFor(x => x.StartAt).GreaterThan(DateTime.Now.AddMinutes(-5)).WithMessage("يجب اختيار موعد متاح.");
        RuleFor(x => x.PatientName).NotEmpty().MaximumLength(200).WithMessage("اسم المريض مطلوب.");
        RuleFor(x => x.Phone).NotEmpty().Must(PhoneNormalizer.IsValidEgyptian).WithMessage("رقم الموبايل المصري غير صحيح.");
    }
}
