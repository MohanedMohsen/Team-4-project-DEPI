using FluentValidation;
using MediCare.Application.Common;
using Microsoft.AspNetCore.Http;

namespace MediCare.Web.Areas.Admin.Models;

public class CreateUserVm
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Specialty { get; set; } = "طب عام";
    public int SlotMinutes { get; set; } = 15;
    public IFormFile? ProfileImage { get; set; }
    public IFormFile? SignatureImage { get; set; }
    public IFormFile? PrescriptionTemplateImage { get; set; }
}

public class EditUserVm
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? Specialty { get; set; }
    public string? ProfileImagePath { get; set; }
    public IFormFile? ProfileImage { get; set; }
    public bool RemoveProfileImage { get; set; }
    public string? SignaturePath { get; set; }
    public IFormFile? SignatureImage { get; set; }
    public bool RemoveSignature { get; set; }
    public string? PrescriptionTemplatePath { get; set; }
    public IFormFile? PrescriptionTemplateImage { get; set; }
    public bool RemovePrescriptionTemplate { get; set; }
    public int TemplateTopMm { get; set; } = 40;
    public int TemplateBottomMm { get; set; } = 35;
    public int TemplateSideMm { get; set; } = 15;
    public bool TemplateHasSignature { get; set; }
}

public class ServiceVm
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Duration { get; set; } = 15;
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;
}

public class WorkingHourVm
{
    public int DoctorId { get; set; }
    public int DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; } = new(10, 0);
    public TimeOnly EndTime { get; set; } = new(18, 0);
    public TimeOnly? BreakStart { get; set; }
    public TimeOnly? BreakEnd { get; set; }
}

public class TimeOffVm
{
    public int DoctorId { get; set; }
    public DateOnly FromDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly ToDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string Reason { get; set; } = string.Empty;
    public bool ForceCreate { get; set; }
}

public class ClinicSettingsVm
{
    public int Id { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? WhatsAppPhoneNumberId { get; set; }
    public bool DepositEnabled { get; set; }
    public decimal DepositPercent { get; set; }
    public string CashInstructions { get; set; } = string.Empty;
    public string VodafoneCashInstructions { get; set; } = string.Empty;
    public string InstaPayInstructions { get; set; } = string.Empty;
    public string BankTransferInstructions { get; set; } = string.Empty;
    public int CancelWindowHours { get; set; }
    public int PendingExpiryMinutes { get; set; } = 60;
    public string PublicSlug { get; set; } = string.Empty;
    public string? SeoTitle { get; set; }
    public IFormFile? HeroDoctorImage { get; set; }
    public IFormFile? ClinicLogoImage { get; set; }
}

public class CreateUserVmValidator : AbstractValidator<CreateUserVm>
{
    public CreateUserVmValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200).WithMessage("الاسم مطلوب.");
        RuleFor(x => x.Email).NotEmpty().EmailAddress().WithMessage("البريد الإلكتروني غير صحيح.");
        RuleFor(x => x.PhoneNumber).NotEmpty().Must(PhoneNormalizer.IsValidEgyptian).WithMessage("رقم الموبايل المصري غير صحيح.");
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).WithMessage("كلمة المرور 8 أحرف على الأقل.");
        RuleFor(x => x.Role).NotEmpty().WithMessage("يجب تحديد الدور.");
    }
}

public class ClinicSettingsVmValidator : AbstractValidator<ClinicSettingsVm>
{
    public ClinicSettingsVmValidator()
    {
        RuleFor(x => x.ClinicName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(20);
        RuleFor(x => x.DepositPercent).InclusiveBetween(0, 100);
        RuleFor(x => x.CancelWindowHours).InclusiveBetween(0, 168);
        RuleFor(x => x.PendingExpiryMinutes).InclusiveBetween(5, 1440);
        RuleFor(x => x.PublicSlug).NotEmpty().MaximumLength(150);
    }
}
