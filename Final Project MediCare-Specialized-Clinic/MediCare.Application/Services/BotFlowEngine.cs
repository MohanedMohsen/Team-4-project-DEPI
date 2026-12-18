using System.Text.Json;
using System.Text.RegularExpressions;
using MediCare.Application.Common;
using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Application.Services;

public partial class BotFlowEngine : IBotFlowEngine
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAppointmentService _appointmentService;
    private readonly IWhatsAppService _whatsAppService;

    [GeneratedRegex(@"MC-\d{6}", RegexOptions.IgnoreCase)]
    private static partial Regex VerificationCodeRegex();

    public BotFlowEngine(
        IUnitOfWork unitOfWork,
        IAppointmentService appointmentService,
        IWhatsAppService whatsAppService)
    {
        _unitOfWork = unitOfWork;
        _appointmentService = appointmentService;
        _whatsAppService = whatsAppService;
    }

    public async Task<BotReplyDto> HandleAsync(BotIncomingMessageDto message, CancellationToken cancellationToken = default)
    {
        var normalizedPhone = PhoneNormalizer.NormalizeEgyptian(message.FromPhone);
        var conversation = await _unitOfWork.Repository<WhatsAppConversation>()
            .FirstOrDefaultAsync(c => c.Phone == normalizedPhone, cancellationToken);

        if (conversation is null)
        {
            conversation = new WhatsAppConversation
            {
                Phone = normalizedPhone,
                State = ConversationState.Idle,
                ContextJson = "{}",
                LastInboundAt = DateTime.UtcNow,
                WindowExpiresAt = DateTime.UtcNow.AddHours(24)
            };
            await _unitOfWork.Repository<WhatsAppConversation>().AddAsync(conversation, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        else
        {
            conversation.LastInboundAt = DateTime.UtcNow;
            conversation.WindowExpiresAt = DateTime.UtcNow.AddHours(24);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(message.WaMessageId))
        {
            var duplicate = await _unitOfWork.Repository<WhatsAppMessage>()
                .AnyAsync(m => m.WaMessageId == message.WaMessageId, cancellationToken);
            if (duplicate)
                return new BotReplyDto { ReplyText = string.Empty, NewState = conversation.State };
        }

        var incomingText = (message.InteractiveId ?? message.TextBody ?? string.Empty).Trim();

        await _unitOfWork.Repository<WhatsAppMessage>().AddAsync(new WhatsAppMessage
        {
            ConversationId = conversation.Id,
            WaMessageId = string.IsNullOrWhiteSpace(message.WaMessageId) ? Guid.NewGuid().ToString("N") : message.WaMessageId,
            Direction = MessageDirection.In,
            Type = string.IsNullOrWhiteSpace(message.AudioMediaId) ? MsgType.Text : MsgType.Voice,
            Body = incomingText,
            MediaUrl = message.AudioMediaId,
            Status = DeliveryStatus.Delivered,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var codeMatch = VerificationCodeRegex().Match(incomingText);
        if (codeMatch.Success)
        {
            var verifiedAppt = await _appointmentService.ConfirmByVerificationCodeAsync(normalizedPhone, codeMatch.Value, cancellationToken);
            if (verifiedAppt is not null)
            {
                var settings = await _unitOfWork.Repository<ClinicSettings>().Query().FirstOrDefaultAsync(cancellationToken);
                var reply = verifiedAppt.DepositStatus == DepositStatus.Pending && settings is not null
                    ? BuildDepositReplyText(verifiedAppt, settings)
                    : $"تم التحقق من رقمك وتأكيد حجزك بنجاح!\nالمريض: {verifiedAppt.PatientName}\nالخدمة: {verifiedAppt.ServiceName}\nالموعد: {ArabicTimeFormatter.FormatDateTime(verifiedAppt.StartAt)}\nالعنوان: {settings?.Address}";

                conversation.State = ConversationState.Idle;
                conversation.ContextJson = "{}";
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _whatsAppService.SendTextAsync(normalizedPhone, reply, verifiedAppt.Id, cancellationToken);
                return new BotReplyDto { ReplyText = reply, NewState = conversation.State, CreatedAppointmentId = verifiedAppt.Id };
            }
        }

        string replyText;
        int? createdApptId = null;

        if (incomingText is "new_booking" || (conversation.State != ConversationState.Booking && (incomingText.Contains("حجز") || incomingText.Contains("احجز"))))
        {
            conversation.State = ConversationState.Booking;
            conversation.ContextJson = "{}";
            replyText = await StartBookingStepAsync(conversation, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _whatsAppService.SendTextAsync(normalizedPhone, replyText, null, cancellationToken);
        }
        else if (incomingText is "my_appointment" || (conversation.State != ConversationState.Booking && (incomingText.Contains("موعدي") || incomingText.Contains("دوري"))))
        {
            conversation.State = ConversationState.Idle;
            replyText = await HandleMyAppointmentAsync(normalizedPhone, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _whatsAppService.SendTextAsync(normalizedPhone, replyText, null, cancellationToken);
        }
        else if (incomingText is "cancel_booking" || (conversation.State != ConversationState.Booking && incomingText.Contains("إلغاء")))
        {
            conversation.State = ConversationState.Cancelling;
            replyText = await HandleCancelAsync(normalizedPhone, conversation, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _whatsAppService.SendTextAsync(normalizedPhone, replyText, null, cancellationToken);
        }
        else if (incomingText is "talk_reception" || (conversation.State != ConversationState.Booking && incomingText.Contains("استقبال")))
        {
            conversation.State = ConversationState.TalkingToReception;
            replyText = "تم تسجيل طلبك للتواصل مع الاستقبال، وسيتم الرد عليك خلال مواعيد عمل العيادة.";
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _whatsAppService.SendTextAsync(normalizedPhone, replyText, null, cancellationToken);
        }
        else if (conversation.State == ConversationState.Booking)
        {
            (replyText, createdApptId) = await ContinueBookingStepAsync(conversation, normalizedPhone, incomingText, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _whatsAppService.SendTextAsync(normalizedPhone, replyText, createdApptId, cancellationToken);
        }
        else
        {
            conversation.State = ConversationState.Idle;
            replyText = "أهلاً بك في العيادة! اختر من القائمة التالية:";
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _whatsAppService.SendInteractiveMenuAsync(
                normalizedPhone,
                replyText,
                [
                    ("new_booking", "حجز جديد"),
                    ("my_appointment", "موعدي"),
                    ("cancel_booking", "إلغاء موعد"),
                    ("talk_reception", "التحدث مع الاستقبال")
                ],
                null,
                cancellationToken);
        }

        return new BotReplyDto
        {
            ReplyText = replyText,
            NewState = conversation.State,
            CreatedAppointmentId = createdApptId
        };
    }

    public async Task SetStateAsync(int conversationId, ConversationState state, string? contextJson = null, CancellationToken cancellationToken = default)
    {
        var conversation = await _unitOfWork.Repository<WhatsAppConversation>().GetByIdAsync(conversationId, cancellationToken)
            ?? throw new KeyNotFoundException("المحادثة غير موجودة.");

        conversation.State = state;
        if (contextJson is not null)
            conversation.ContextJson = contextJson;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<string> StartBookingStepAsync(WhatsAppConversation conversation, CancellationToken cancellationToken)
    {
        var services = await _unitOfWork.Repository<Service>().Query()
            .AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.Id).ToListAsync(cancellationToken);

        if (services.Count == 0)
        {
            conversation.State = ConversationState.Idle;
            return "عذراً، لا توجد خدمات متاحة للحجز حالياً.";
        }

        var doctor = await _unitOfWork.Repository<Doctor>().Query().AsNoTracking().FirstOrDefaultAsync(d => d.IsPublic, cancellationToken);
        if (doctor is null)
        {
            conversation.State = ConversationState.Idle;
            return "عذراً، لا يوجد طبيب متاح حالياً.";
        }

        conversation.ContextJson = JsonSerializer.Serialize(new BookingContext
        {
            Step = "service",
            DoctorId = doctor.Id
        });

        var lines = services.Select((s, idx) => $"{idx + 1}- {s.Name} ({s.Duration} د — {s.Price:0} ج.م)");
        return "اختر رقم الخدمة المطلوبة:\n" + string.Join("\n", lines);
    }

    private async Task<(string Reply, int? CreatedAppointmentId)> ContinueBookingStepAsync(
        WhatsAppConversation conversation,
        string phone,
        string input,
        CancellationToken cancellationToken)
    {
        var ctx = JsonSerializer.Deserialize<BookingContext>(conversation.ContextJson) ?? new BookingContext();
        var services = await _unitOfWork.Repository<Service>().Query().AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.Id).ToListAsync(cancellationToken);

        if (ctx.Step == "service")
        {
            if (!int.TryParse(input, out var idx) || idx < 1 || idx > services.Count)
                return ("يرجى إرسال رقم صحيح للخدمة من القائمة.", null);

            var chosen = services[idx - 1];
            var days = await _appointmentService.GetAvailableDaysAsync(ctx.DoctorId, chosen.Id, 7, cancellationToken);
            if (days.Count == 0)
            {
                conversation.State = ConversationState.Idle;
                conversation.ContextJson = "{}";
                return ("عذراً، لا توجد أيام متاحة خلال الأسبوع القادم.", null);
            }

            ctx.ServiceId = chosen.Id;
            ctx.Step = "day";
            ctx.AvailableDays = days.Select(d => d.ToString("yyyy-MM-dd")).ToList();
            conversation.ContextJson = JsonSerializer.Serialize(ctx);

            var dayLines = ctx.AvailableDays.Select((d, i) => $"{i + 1}- {d}");
            return ($"اخترت: {chosen.Name}\nاختر رقم اليوم المتاح:\n" + string.Join("\n", dayLines), null);
        }

        if (ctx.Step == "day")
        {
            if (!int.TryParse(input, out var idx) || idx < 1 || idx > ctx.AvailableDays.Count)
                return ("يرجى إرسال رقم صحيح لليوم.", null);

            var chosenDay = DateOnly.Parse(ctx.AvailableDays[idx - 1]);
            var slots = (await _appointmentService.GetSlotsAsync(ctx.DoctorId, chosenDay, ctx.ServiceId, cancellationToken))
                .Where(s => s.IsAvailable)
                .Take(10)
                .ToList();

            if (slots.Count == 0)
                return ("هذا اليوم امتلأ، يرجى اختيار رقم يوم آخر.", null);

            ctx.SelectedDate = chosenDay.ToString("yyyy-MM-dd");
            ctx.Step = "slot";
            ctx.AvailableSlots = slots.Select(s => s.StartAt.ToString("yyyy-MM-ddTHH:mm")).ToList();
            conversation.ContextJson = JsonSerializer.Serialize(ctx);

            var slotLines = slots.Select((s, i) => $"{i + 1}- {ArabicTimeFormatter.FormatTime(s.StartAt)}");
            return ($"المواعيد المتاحة يوم {ctx.SelectedDate}:\n" + string.Join("\n", slotLines), null);
        }

        if (ctx.Step == "slot")
        {
            if (!int.TryParse(input, out var idx) || idx < 1 || idx > ctx.AvailableSlots.Count)
                return ("يرجى إرسال رقم صحيح للموعد.", null);

            ctx.SelectedSlot = ctx.AvailableSlots[idx - 1];
            ctx.Step = "name";
            conversation.ContextJson = JsonSerializer.Serialize(ctx);

            return ("أدخل اسم المريض بالكامل:", null);
        }

        if (ctx.Step == "name")
        {
            if (input.Equals("إلغاء", StringComparison.OrdinalIgnoreCase) || input.Equals("cancel", StringComparison.OrdinalIgnoreCase))
            {
                conversation.State = ConversationState.Idle;
                conversation.ContextJson = "{}";
                return ("تم إلغاء خطوات الحجز.", null);
            }

            var patientName = input.Trim();
            if (string.IsNullOrWhiteSpace(patientName) || patientName.Length < 2 || patientName.Length > 200)
                return ("يرجى إدخال اسم المريض بالكامل بشكل صحيح (من 2 إلى 200 حرف):", null);

            ctx.PatientName = patientName;
            ctx.Step = "confirm";
            conversation.ContextJson = JsonSerializer.Serialize(ctx);

            var dt = DateTime.Parse(ctx.SelectedSlot!);
            return ($"المريض: {ctx.PatientName}\nلتأكيد الحجز يوم {dt:yyyy-MM-dd} الساعة {ArabicTimeFormatter.FormatTime(dt)} اكتب \"تأكيد\" أو \"إلغاء\".", null);
        }

        if (ctx.Step == "confirm")
        {
            if (input.Contains("إلغاء") || input.Equals("cancel", StringComparison.OrdinalIgnoreCase))
            {
                conversation.State = ConversationState.Idle;
                conversation.ContextJson = "{}";
                return ("تم إلغاء خطوات الحجز.", null);
            }

            if (!input.Contains("تأكيد") && !input.Equals("confirm", StringComparison.OrdinalIgnoreCase) && input != "1")
                return ("يرجى كتابة \"تأكيد\" لإتمام الحجز أو \"إلغاء\".", null);

            try
            {
                var startAt = DateTime.Parse(ctx.SelectedSlot!);
                var booked = await _appointmentService.BookAsync(new BookAppointmentDto
                {
                    DoctorId = ctx.DoctorId,
                    ServiceId = ctx.ServiceId,
                    StartAt = startAt,
                    Source = BookingSource.WhatsApp,
                    PatientName = ctx.PatientName!,
                    Phone = phone,
                    DepositMethod = PaymentMethod.InstaPay
                }, cancellationToken);

                conversation.State = ConversationState.Idle;
                conversation.ContextJson = "{}";

                var settings = await _unitOfWork.Repository<ClinicSettings>().Query().FirstOrDefaultAsync(cancellationToken);
                var msg = booked.DepositStatus == DepositStatus.Pending && settings is not null
                    ? BuildDepositReplyText(booked, settings)
                    : $"تم تأكيد حجزك بنجاح!\nالمريض: {booked.PatientName}\nالخدمة: {booked.ServiceName}\nالموعد: {ArabicTimeFormatter.FormatDateTime(booked.StartAt)}\nالعنوان: {settings?.Address}";

                return (msg, booked.Id);
            }
            catch (Exception ex)
            {
                conversation.State = ConversationState.Idle;
                conversation.ContextJson = "{}";
                return (ex.Message, null);
            }
        }

        conversation.State = ConversationState.Idle;
        conversation.ContextJson = "{}";
        return ("اكتب \"حجز\" للبدء من جديد.", null);
    }

    private async Task<string> HandleMyAppointmentAsync(string phone, CancellationToken cancellationToken)
    {
        var upcoming = await _unitOfWork.Repository<Appointment>().Query()
            .AsNoTracking()
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Patient)
            .Include(a => a.Service)
            .Where(a => a.Patient.Phone == phone
                        && a.StartAt >= DateTime.Today
                        && a.Status != AppointmentStatus.Cancelled
                        && a.Status != AppointmentStatus.Completed)
            .OrderBy(a => a.StartAt)
            .ToListAsync(cancellationToken);

        if (upcoming.Count == 0)
            return "لا توجد لديك مواعيد قادمة مسجلة حالياً.";

        var entries = new List<string>();
        foreach (var appt in upcoming)
        {
            var pos = await _appointmentService.GetQueuePositionAsync(appt.Id, cancellationToken);
            var queueText = pos.HasValue ? $"\nترتيبك في الطابور الآن: #{pos.Value}" : "";
            entries.Add($"المريض: {appt.Patient.FullName}\nالطبيب: د. {appt.Doctor.User.FullName}\nالخدمة: {appt.Service.Name}\nالتاريخ: {ArabicTimeFormatter.FormatDateTime(appt.StartAt)}\nالحالة: {appt.Status}{queueText}");
        }

        return (upcoming.Count == 1 ? "موعدك القادم:\n" : "المواعيد القادمة على هذا الرقم:\n") + string.Join("\n---\n", entries);
    }

    private async Task<string> HandleCancelAsync(string phone, WhatsAppConversation conversation, CancellationToken cancellationToken)
    {
        var appt = await _unitOfWork.Repository<Appointment>().Query()
            .Include(a => a.Patient)
            .Where(a => a.Patient.Phone == phone
                        && a.StartAt >= DateTime.Now
                        && a.Status != AppointmentStatus.Cancelled
                        && a.Status != AppointmentStatus.Completed)
            .OrderBy(a => a.StartAt)
            .FirstOrDefaultAsync(cancellationToken);

        conversation.State = ConversationState.Idle;

        if (appt is null)
            return "لا يوجد موعد قادم لإلغائه.";

        await _appointmentService.CancelAsync(new CancelAppointmentDto
        {
            AppointmentId = appt.Id,
            CancelReason = "إلغاء من المريض عبر واتساب"
        }, cancellationToken);

        return $"تم إلغاء موعد {appt.Patient.FullName} يوم {ArabicTimeFormatter.FormatDateTime(appt.StartAt)} بنجاح.";
    }

    private static string BuildDepositReplyText(AppointmentDto appt, ClinicSettings settings)
    {
        return $"تم تسجيل موعدك (بانتظار سداد العربون: {appt.DepositAmount:0.##} ج.م):\n" +
               $"المريض: {appt.PatientName}\n" +
               $"الخدمة: {appt.ServiceName} — {ArabicTimeFormatter.FormatDateTime(appt.StartAt)}\n\n" +
               $"طرق السداد المتاحة:\n" +
               $"• كاش: {settings.CashInstructions}\n" +
               $"• فودافون كاش: {settings.VodafoneCashInstructions}\n" +
               $"• إنستاباي: {settings.InstaPayInstructions}\n" +
               $"• تحويل بنكي: {settings.BankTransferInstructions}";
    }

    private sealed class BookingContext
    {
        public string Step { get; set; } = "service";
        public int DoctorId { get; set; }
        public int ServiceId { get; set; }
        public List<string> AvailableDays { get; set; } = new();
        public string? SelectedDate { get; set; }
        public List<string> AvailableSlots { get; set; } = new();
        public string? SelectedSlot { get; set; }
        public string? PatientName { get; set; }
    }
}
