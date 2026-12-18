using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Application.Services;

public class BillingService : IBillingService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAppointmentStateMachine _stateMachine;
    private readonly IRealtimeNotifier _realtimeNotifier;

    public BillingService(
        IUnitOfWork unitOfWork,
        IAppointmentStateMachine stateMachine,
        IRealtimeNotifier realtimeNotifier)
    {
        _unitOfWork = unitOfWork;
        _stateMachine = stateMachine;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<Invoice> GetOrCreateAppointmentInvoiceAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var invoice = await _unitOfWork.Repository<Invoice>().Query()
            .Include(i => i.Appointment)
            .FirstOrDefaultAsync(i => i.AppointmentId == appointmentId, cancellationToken);

        if (invoice is not null) return invoice;

        var appointment = await _unitOfWork.Repository<Appointment>().Query()
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == appointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("الموعد غير موجود.");

        invoice = new Invoice
        {
            AppointmentId = appointment.Id,
            PatientId = appointment.PatientId,
            Total = appointment.Service.Price,
            Paid = 0m,
            Remaining = appointment.Service.Price,
            Status = InvoiceStatus.Unpaid,
            IssuedAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Invoice>().AddAsync(invoice, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return invoice;
    }

    public async Task<Invoice> RecordPaymentAsync(RecordPaymentDto dto, CancellationToken cancellationToken = default)
    {
        var invoice = await GetOrCreateAppointmentInvoiceAsync(dto.AppointmentId, cancellationToken);
        var appointment = await _unitOfWork.Repository<Appointment>().GetByIdAsync(dto.AppointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("الموعد غير موجود.");

        if (invoice.Remaining <= 0)
            throw new InvalidOperationException("هذه الفاتورة مدفوعة بالكامل بالفعل.");

        if (dto.Amount > invoice.Remaining)
            throw new InvalidOperationException("المبلغ المدفوع يتجاوز المبلغ المتبقي على الفاتورة.");

        invoice.ApplyPayment(dto.Amount, dto.Method, dto.Note);

        if (appointment.DepositStatus == DepositStatus.Pending && invoice.Paid >= appointment.DepositAmount)
        {
            appointment.DepositStatus = DepositStatus.Paid;
            appointment.DepositMethod = dto.Method;
            if (appointment.Status == AppointmentStatus.Pending)
                _stateMachine.Transition(appointment, AppointmentStatus.Confirmed);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _realtimeNotifier.NotifyQueueUpdatedAsync(appointment.DoctorId, cancellationToken);
        return invoice;
    }

    public async Task<decimal> GetTodayCollectedAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var start = date.ToDateTime(TimeOnly.MinValue);
        var end = start.AddDays(1);

        return await _unitOfWork.Repository<Invoice>().Query()
            .AsNoTracking()
            .Where(i => i.PaidAt >= start && i.PaidAt < end)
            .SumAsync(i => (decimal?)i.Paid, cancellationToken) ?? 0m;
    }
}
