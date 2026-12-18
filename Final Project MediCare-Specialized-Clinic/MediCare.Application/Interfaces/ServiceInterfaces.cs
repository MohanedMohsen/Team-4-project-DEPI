using MediCare.Application.DTOs;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;

namespace MediCare.Application.Interfaces;

public interface IAppointmentService
{
    Task<IReadOnlyList<SlotDto>> GetSlotsAsync(int doctorId, DateOnly date, int? serviceId = null, CancellationToken cancellationToken = default);
    Task<DateTime?> GetNextSuggestedStartAsync(int doctorId, DateOnly date, int? serviceId = null, CancellationToken cancellationToken = default);
    Task<SuggestedStartResultDto> GetSuggestedStartDetailsAsync(int doctorId, DateOnly date, int? serviceId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DateOnly>> GetAvailableDaysAsync(int doctorId, int serviceId, int daysAhead = 7, CancellationToken cancellationToken = default);
    Task<AppointmentDto> BookAsync(BookAppointmentDto dto, CancellationToken cancellationToken = default);
    Task ConfirmAsync(int appointmentId, CancellationToken cancellationToken = default);
    Task<AppointmentDto?> ConfirmByVerificationCodeAsync(string phone, string code, CancellationToken cancellationToken = default);
    Task<AppointmentDto> RescheduleAsync(RescheduleAppointmentDto dto, CancellationToken cancellationToken = default);
    Task CancelAsync(CancelAppointmentDto dto, CancellationToken cancellationToken = default);
    Task CheckInAsync(int appointmentId, CancellationToken cancellationToken = default);
    Task StartVisitAsync(int appointmentId, CancellationToken cancellationToken = default);
    Task CompleteVisitAsync(int appointmentId, CancellationToken cancellationToken = default);
    Task ConfirmDepositAsync(int appointmentId, PaymentMethod method, CancellationToken cancellationToken = default);
    Task WaiveDepositAsync(int appointmentId, string waivedByUserId, CancellationToken cancellationToken = default);
    Task<int?> GetQueuePositionAsync(int appointmentId, CancellationToken cancellationToken = default);
    Task<ReceptionTodaySummaryDto> GetReceptionTodayBoardAsync(DateOnly date, int? doctorId = null, CancellationToken cancellationToken = default);
    Task<int> ExpireStalePendingAsync(CancellationToken cancellationToken = default);
}

public interface IBillingService
{
    Task<Invoice> GetOrCreateAppointmentInvoiceAsync(int appointmentId, CancellationToken cancellationToken = default);
    Task<Invoice> RecordPaymentAsync(RecordPaymentDto dto, CancellationToken cancellationToken = default);
    Task<decimal> GetTodayCollectedAsync(DateOnly date, CancellationToken cancellationToken = default);
}

public interface IVisitService
{
    Task<Visit> SaveVisitAsync(SaveVisitDto dto, CancellationToken cancellationToken = default);
    Task<Prescription> CreatePrescriptionAsync(CreatePrescriptionDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PatientTimelineItemDto>> GetPatientTimelineAsync(int patientId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DrugBrandDto>> SearchBrandsAsync(string term, int take = 20, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DosageFormDto>> GetDosageFormsForBrandAsync(int brandId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DrugOptionDto>> GetDrugsForBrandAndFormAsync(int brandId, int dosageFormId, int? doctorId = null, CancellationToken cancellationToken = default);
    Task<DrugOptionDto> QuickAddCustomDrugAsync(QuickAddCustomDrugDto dto, CancellationToken cancellationToken = default);
    Task<Attachment> AddAttachmentAsync(int visitId, string fileName, string blobUrl, AttachmentKind kind, CancellationToken cancellationToken = default);
}

public interface IBotFlowEngine
{
    Task<BotReplyDto> HandleAsync(BotIncomingMessageDto message, CancellationToken cancellationToken = default);
    Task SetStateAsync(int conversationId, ConversationState state, string? contextJson = null, CancellationToken cancellationToken = default);
}

public interface IAuditService
{
    Task LogAsync(string? userId, string action, string entity, string entityId, object? oldValues = null, object? newValues = null, CancellationToken cancellationToken = default);
}

public interface IRealtimeNotifier
{
    Task NotifyQueueUpdatedAsync(int doctorId, CancellationToken cancellationToken = default);
    Task NotifyStaffMessageAsync(StaffChatMessageDto message, CancellationToken cancellationToken = default);
}

public interface IStaffChatService
{
    Task<StaffChatSnapshotDto> GetSnapshotAsync(string userId, int take = 80, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StaffChatMessageDto>> GetRecentMessagesAsync(int take = 20, CancellationToken cancellationToken = default);
    Task<StaffChatMessageDto> SendMessageAsync(string senderUserId, string body, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(string userId, int? upToMessageId = null, CancellationToken cancellationToken = default);
}
