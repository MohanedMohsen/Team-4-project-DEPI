using FluentValidation;
using MediCare.Application.Common;
using MediCare.Application.DTOs;

namespace MediCare.Application.Validators;

public class BookAppointmentDtoValidator : AbstractValidator<BookAppointmentDto>
{
    public BookAppointmentDtoValidator()
    {
        RuleFor(x => x.DoctorId).GreaterThan(0).WithMessage("يجب اختيار الطبيب.");
        RuleFor(x => x.ServiceId).GreaterThan(0).WithMessage("يجب اختيار نوع الخدمة.");
        RuleFor(x => x.StartAt).GreaterThan(DateTime.Now.AddMinutes(-5)).WithMessage("موعد الحجز يجب أن يكون في المستقبل.");

        When(x => !x.PatientId.HasValue || x.PatientId.Value <= 0, () =>
        {
            RuleFor(x => x.PatientName).NotEmpty().MaximumLength(200).WithMessage("اسم المريض مطلوب.");
            RuleFor(x => x.Phone)
                .NotEmpty().WithMessage("رقم الموبايل مطلوب.")
                .Must(PhoneNormalizer.IsValidEgyptian).WithMessage("رقم الموبايل يجب أن يكون رقم مصري صحيح (+201XXXXXXXXX).");
        });
    }
}

public class RescheduleAppointmentDtoValidator : AbstractValidator<RescheduleAppointmentDto>
{
    public RescheduleAppointmentDtoValidator()
    {
        RuleFor(x => x.AppointmentId).GreaterThan(0);
        RuleFor(x => x.NewStartAt).GreaterThan(DateTime.Now).WithMessage("الموعد الجديد يجب أن يكون في المستقبل.");
    }
}

public class CancelAppointmentDtoValidator : AbstractValidator<CancelAppointmentDto>
{
    public CancelAppointmentDtoValidator()
    {
        RuleFor(x => x.AppointmentId).GreaterThan(0);
        RuleFor(x => x.CancelReason).MaximumLength(500);
    }
}
