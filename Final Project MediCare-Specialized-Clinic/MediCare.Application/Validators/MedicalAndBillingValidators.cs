using FluentValidation;
using MediCare.Application.DTOs;

namespace MediCare.Application.Validators;

public class SaveVisitDtoValidator : AbstractValidator<SaveVisitDto>
{
    public SaveVisitDtoValidator()
    {
        RuleFor(x => x.AppointmentId).GreaterThan(0);
    }
}

public class PrescriptionItemInputDtoValidator : AbstractValidator<PrescriptionItemInputDto>
{
    public PrescriptionItemInputDtoValidator()
    {
        RuleFor(x => x.DrugId).GreaterThan(0).WithMessage("يجب اختيار الدواء.");
        RuleFor(x => x.Dose).NotEmpty().MaximumLength(200).WithMessage("الجرعة مطلوبة.");
        RuleFor(x => x.Frequency).NotEmpty().MaximumLength(200).WithMessage("التكرار مطلوب.");
        RuleFor(x => x.DurationDays).InclusiveBetween(1, 365).WithMessage("المدة يجب أن تكون بين 1 و 365 يوم.");
        RuleFor(x => x.Instructions).MaximumLength(500);
    }
}

public class CreatePrescriptionDtoValidator : AbstractValidator<CreatePrescriptionDto>
{
    public CreatePrescriptionDtoValidator()
    {
        RuleFor(x => x.VisitId).GreaterThan(0);
        RuleFor(x => x.Items).NotEmpty().WithMessage("يجب إضافة دواء واحد على الأقل في الروشتة.");
        RuleForEach(x => x.Items).SetValidator(new PrescriptionItemInputDtoValidator());
    }
}

public class QuickAddCustomDrugDtoValidator : AbstractValidator<QuickAddCustomDrugDto>
{
    public QuickAddCustomDrugDtoValidator()
    {
        RuleFor(x => x.DoctorId).GreaterThan(0);
        RuleFor(x => x.BrandNameEn).NotEmpty().MaximumLength(250).WithMessage("اسم الدواء مطلوب.");
        RuleFor(x => x.DosageFormId).GreaterThan(0).WithMessage("يجب اختيار الشكل الدوائي.");
        RuleFor(x => x.Concentration).MaximumLength(150);
    }
}

public class RecordPaymentDtoValidator : AbstractValidator<RecordPaymentDto>
{
    public RecordPaymentDtoValidator()
    {
        RuleFor(x => x.AppointmentId).GreaterThan(0);
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("المبلغ يجب أن يكون أكبر من صفر.");
        RuleFor(x => x.Note).MaximumLength(500).WithMessage("الملاحظة يجب ألا تتجاوز 500 حرف.");
    }
}
