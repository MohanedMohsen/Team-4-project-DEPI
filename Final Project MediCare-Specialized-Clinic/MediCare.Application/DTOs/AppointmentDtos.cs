using MediCare.Domain.Enums;

namespace MediCare.Application.DTOs;

public record SlotDto(DateTime StartAt, DateTime EndAt, bool IsAvailable);

public record SuggestedStartResultDto(
    DateTime? SuggestedStart,
    bool HasWorkingHours,
    bool IsOnTimeOff,
    string? Message);

public class BookAppointmentDto
{
    public int DoctorId { get; set; }
    public int? PatientId { get; set; }
    public int ServiceId { get; set; }
    public DateTime StartAt { get; set; }
    public BookingSource Source { get; set; } = BookingSource.Web;
    public string PatientName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public PaymentMethod? DepositMethod { get; set; }
    public bool ForcePendingWebsiteVerification { get; set; }
    public bool AutoConfirmReception { get; set; }
    public decimal? PaidAmount { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public string? PaymentNote { get; set; }
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public string? ChronicConditions { get; set; }
    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public decimal? BloodSugar { get; set; }
    public decimal? TemperatureC { get; set; }
}

public class RescheduleAppointmentDto
{
    public int AppointmentId { get; set; }
    public DateTime NewStartAt { get; set; }
}

public class CancelAppointmentDto
{
    public int AppointmentId { get; set; }
    public string CancelReason { get; set; } = string.Empty;
}

public class AppointmentDto
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientPhone { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public decimal ServicePrice { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public AppointmentStatus Status { get; set; }
    public BookingSource Source { get; set; }
    public string? VerificationCode { get; set; }
    public decimal DepositAmount { get; set; }
    public DepositStatus DepositStatus { get; set; }
    public PaymentMethod? DepositMethod { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public string? CancelReason { get; set; }
    public int? InvoiceId { get; set; }
    public decimal InvoiceTotal { get; set; }
    public decimal InvoicePaid { get; set; }
    public decimal InvoiceRemaining { get; set; }
    public PaymentMethod? InvoiceMethod { get; set; }
    public InvoiceStatus InvoiceStatus { get; set; } = InvoiceStatus.Unpaid;
    public DateTime? InvoicePaidAt { get; set; }
    public string? InvoiceNote { get; set; }
}

public class ReceptionBoardItemDto
{
    public int AppointmentId { get; set; }
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientPhone { get; set; } = string.Empty;
    public bool IsPhoneVerified { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public AppointmentStatus Status { get; set; }
    public BookingSource Source { get; set; }
    public int? QueuePosition { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public decimal DepositAmount { get; set; }
    public DepositStatus DepositStatus { get; set; }
    public PaymentMethod? DepositMethod { get; set; }
    public decimal InvoiceTotal { get; set; }
    public decimal InvoicePaid { get; set; }
    public decimal InvoiceRemaining { get; set; }
    public PaymentMethod? InvoiceMethod { get; set; }
    public InvoiceStatus InvoiceStatus { get; set; } = InvoiceStatus.Unpaid;
    public DateTime? InvoicePaidAt { get; set; }
    public string? InvoiceNote { get; set; }
}

public class ReceptionTodaySummaryDto
{
    public DateOnly Date { get; set; }
    public int TodayBookings { get; set; }
    public int CheckedInCount { get; set; }
    public int RemainingCount { get; set; }
    public decimal MoneyCollectedToday { get; set; }
    public IReadOnlyList<ReceptionBoardItemDto> PendingItems { get; set; } = [];
    public int PendingCount => PendingItems.Count;
    public IReadOnlyList<ReceptionBoardItemDto> Items { get; set; } = [];
}

public class RecordPaymentDto
{
    public int AppointmentId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public string? Note { get; set; }
}

public class BotIncomingMessageDto
{
    public string FromPhone { get; set; } = string.Empty;
    public string WaMessageId { get; set; } = string.Empty;
    public string? TextBody { get; set; }
    public string? InteractiveId { get; set; }
    public string? AudioMediaId { get; set; }
    public string? SenderProfileName { get; set; }
}

public class BotReplyDto
{
    public string ReplyText { get; set; } = string.Empty;
    public ConversationState NewState { get; set; }
    public int? CreatedAppointmentId { get; set; }
}
