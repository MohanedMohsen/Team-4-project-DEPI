using FluentValidation;
using MediCare.Application.DTOs;

namespace MediCare.Application.Validators;

public class SendChatMessageDtoValidator : AbstractValidator<SendChatMessageDto>
{
    public SendChatMessageDtoValidator()
    {
        RuleFor(x => x.Body)
            .Must(b => !string.IsNullOrWhiteSpace(b))
            .WithMessage("لا يمكن إرسال رسالة فارغة.")
            .Must(b => (b?.Trim().Length ?? 0) <= 1000)
            .WithMessage("الرسالة يجب ألا تتجاوز 1000 حرف.");
    }
}
