using MediCare.Application.Common;
using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Application.Services;

public class AppointmentService : IAppointmentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAppointmentStateMachine _stateMachine;
    private readonly IRealtimeNotifier _realtimeNotifier;

    public AppointmentService(
        IUnitOfWork unitOfWork,
        IAppointmentStateMachine stateMachine,
        IRealtimeNotifier realtimeNotifier)
    {
        _unitOfWork = unitOfWork;
        _stateMachine = stateMachine;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<IReadOnlyList<SlotDto>> GetSlotsAsync(int doctorId, DateOnly date, int? serviceId = null, CancellationToken cancellationToken = default)
    {
        await ExpireStalePendingAsync(cancellationToken);

        var doctor = await _unitOfWork.Repository<Doctor>().GetByIdAsync(doctorId, cancellationToken)
            ?? throw new KeyNotFoundException("الطبيب غير موجود.");

        var isOnTimeOff = await _unitOfWork.Repository<TimeOff>().AnyAsync(
            t => t.DoctorId == doctorId && t.FromDate <= date && t.ToDate >= date,
            cancellationToken);

        if (isOnTimeOff) return [];

        var dayOfWeek = (int)date.DayOfWeek;
        var workingHours = await _unitOfWork.Repository<WorkingHour>().Query()
            .Where(w => w.DoctorId == doctorId && w.DayOfWeek == dayOfWeek)
            .OrderBy(w => w.StartTime)
            .ToListAsync(cancellationToken);

        if (workingHours.Count == 0) return [];

        int slotDuration = doctor.SlotMinutes > 0 ? doctor.SlotMinutes : 15;
        if (serviceId.HasValue && serviceId.Value > 0)
        {
            var service = await _unitOfWork.Repository<Service>().GetByIdAsync(serviceId.Value, cancellationToken);
            if (service is not null && service.Duration > 0)
                slotDuration = service.Duration;
        }

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.ToDateTime(TimeOnly.MaxValue);

        var booked = await _unitOfWork.Repository<Appointment>().Query()
            .Where(a => a.DoctorId == doctorId
                        && a.StartAt >= dayStart
                        && a.StartAt <= dayEnd
                        && a.Status != AppointmentStatus.Cancelled)
            .Select(a => new { a.StartAt, a.EndAt })
            .ToListAsync(cancellationToken);

        var now = DateTime.Now;
        var slots = new List<SlotDto>();

        foreach (var wh in workingHours)
        {
            var current = date.ToDateTime(wh.StartTime);
            var end = date.ToDateTime(wh.EndTime);
            DateTime? breakStart = wh.BreakStart.HasValue ? date.ToDateTime(wh.BreakStart.Value) : null;
            DateTime? breakEnd = wh.BreakEnd.HasValue ? date.ToDateTime(wh.BreakEnd.Value) : null;

            while (current.AddMinutes(slotDuration) <= end)
            {
                var slotEnd = current.AddMinutes(slotDuration);
                var overlapsBreak = breakStart.HasValue && breakEnd.HasValue
                    && current < breakEnd.Value && breakStart.Value < slotEnd;

                if (!overlapsBreak)
                {
                    var overlapsBooking = booked.Any(b => current < b.EndAt && b.StartAt < slotEnd);
                    var isAvailable = !overlapsBooking && current > now;
                    slots.Add(new SlotDto(current, slotEnd, isAvailable));
                }

                current = slotEnd;
            }
        }

        return slots;
    }

    public async Task<DateTime?> GetNextSuggestedStartAsync(int doctorId, DateOnly date, int? serviceId = null, CancellationToken cancellationToken = default)
        => (await GetSuggestedStartDetailsAsync(doctorId, date, serviceId, cancellationToken)).SuggestedStart;

    public async Task<SuggestedStartResultDto> GetSuggestedStartDetailsAsync(int doctorId, DateOnly date, int? serviceId = null, CancellationToken cancellationToken = default)
    {
        await ExpireStalePendingAsync(cancellationToken);

        if (doctorId <= 0)
            return new SuggestedStartResultDto(null, false, false, "يرجى اختيار الطبيب أولاً.");

        var doctor = await _unitOfWork.Repository<Doctor>().GetByIdAsync(doctorId, cancellationToken);
        if (doctor is null)
            return new SuggestedStartResultDto(null, false, false, "الطبيب غير موجود.");

        var isOnTimeOff = await _unitOfWork.Repository<TimeOff>().AnyAsync(
            t => t.DoctorId == doctorId && t.FromDate <= date && t.ToDate >= date,
            cancellationToken);

        if (isOnTimeOff)
            return new SuggestedStartResultDto(null, false, true, "الطبيب في إجازة في هذا التاريخ — يمكنك إدخال الوقت يدوياً إذا لزم.");

        int requestedDuration = doctor.SlotMinutes > 0 ? doctor.SlotMinutes : 15;
        if (serviceId.HasValue && serviceId.Value > 0)
        {
            var service = await _unitOfWork.Repository<Service>().GetByIdAsync(serviceId.Value, cancellationToken);
            if (service is not null && service.Duration > 0)
                requestedDuration = service.Duration;
        }

        var dayOfWeek = (int)date.DayOfWeek;
        var workingHours = await _unitOfWork.Repository<WorkingHour>().Query()
            .AsNoTracking()
            .Where(w => w.DoctorId == doctorId && w.DayOfWeek == dayOfWeek)
            .OrderBy(w => w.StartTime)
            .ToListAsync(cancellationToken);

        if (workingHours.Count == 0)
            return new SuggestedStartResultDto(null, false, false, "لا توجد ساعات عمل مجدولة للطبيب في هذا اليوم — يمكنك تحديد الوقت يدوياً.");

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var appointments = await _unitOfWork.Repository<Appointment>().Query()
            .AsNoTracking()
            .Include(a => a.Service)
            .Where(a => a.DoctorId == doctorId
                        && a.StartAt >= dayStart
                        && a.StartAt < dayEnd
                        && a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.StartAt)
            .ThenBy(a => a.Id)
            .ToListAsync(cancellationToken);

        if (appointments.Count == 0)
        {
            var slots = await GetSlotsAsync(doctorId, date, serviceId, cancellationToken);
            var firstFree = slots.FirstOrDefault(s => s.IsAvailable)?.StartAt
                ?? slots.FirstOrDefault()?.StartAt
                ?? date.ToDateTime(workingHours[0].StartTime);

            return new SuggestedStartResultDto(firstFree, true, false, null);
        }

        var latest = appointments[^1];
        var latestDuration = latest.Service.Duration > 0
            ? latest.Service.Duration
            : (doctor.SlotMinutes > 0 ? doctor.SlotMinutes : 15);

        var candidate = latest.StartAt.AddMinutes(latestDuration);

        for (int i = 0; i < 200; i++)
        {
            var candidateEnd = candidate.AddMinutes(requestedDuration);
            var overlappingAppointment = appointments.FirstOrDefault(a => candidate < a.EndAt && a.StartAt < candidateEnd);
            if (overlappingAppointment is not null)
            {
                candidate = overlappingAppointment.EndAt;
                continue;
            }

            var firstStart = date.ToDateTime(workingHours[0].StartTime);
            if (candidate < firstStart)
            {
                candidate = firstStart;
                continue;
            }

            DateTime? movedTo = null;

            foreach (var wh in workingHours)
            {
                if (wh.BreakStart.HasValue && wh.BreakEnd.HasValue)
                {
                    var breakStart = date.ToDateTime(wh.BreakStart.Value);
                    var breakEnd = date.ToDateTime(wh.BreakEnd.Value);
                    if (candidate < breakEnd && breakStart < candidateEnd)
                    {
                        movedTo = breakEnd;
                        break;
                    }
                }
            }

            if (movedTo.HasValue)
            {
                candidate = movedTo.Value;
                continue;
            }

            for (int k = 0; k < workingHours.Count - 1; k++)
            {
                var currentShiftStart = date.ToDateTime(workingHours[k].StartTime);
                var currentShiftEnd = date.ToDateTime(workingHours[k].EndTime);
                var nextShiftStart = date.ToDateTime(workingHours[k + 1].StartTime);

                if (candidate >= currentShiftStart && candidate < nextShiftStart && candidateEnd > currentShiftEnd)
                {
                    movedTo = nextShiftStart;
                    break;
                }
            }

            if (movedTo.HasValue)
            {
                candidate = movedTo.Value;
                continue;
            }

            break;
        }

        if (candidate.Date == dayStart)
            return new SuggestedStartResultDto(candidate, true, false, null);

        var fallbackSlot = (await GetSlotsAsync(doctorId, date, serviceId, cancellationToken)).FirstOrDefault(s => s.IsAvailable)?.StartAt;
        return new SuggestedStartResultDto(fallbackSlot, true, false, fallbackSlot.HasValue ? null : "تم الوصول لنهاية ساعات العمل اليوم — يمكنك تعديل الوقت يدوياً.");
    }

    public async Task<IReadOnlyList<DateOnly>> GetAvailableDaysAsync(int doctorId, int serviceId, int daysAhead = 7, CancellationToken cancellationToken = default)
    {
        var result = new List<DateOnly>();
        var today = DateOnly.FromDateTime(DateTime.Today);

        for (int i = 0; i < daysAhead; i++)
        {
            var day = today.AddDays(i);
            var slots = await GetSlotsAsync(doctorId, day, serviceId, cancellationToken);
            if (slots.Any(s => s.IsAvailable))
                result.Add(day);
        }

        return result;
    }

    public async Task<AppointmentDto> BookAsync(BookAppointmentDto dto, CancellationToken cancellationToken = default)
    {
        await ExpireStalePendingAsync(cancellationToken);

        var doctor = await _unitOfWork.Repository<Doctor>().Query()
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == dto.DoctorId, cancellationToken)
            ?? throw new KeyNotFoundException("الطبيب غير موجود.");

        var service = await _unitOfWork.Repository<Service>().GetByIdAsync(dto.ServiceId, cancellationToken)
            ?? throw new KeyNotFoundException("الخدمة غير موجودة.");

        var date = DateOnly.FromDateTime(dto.StartAt);
        var onTimeOff = await _unitOfWork.Repository<TimeOff>().AnyAsync(
            t => t.DoctorId == dto.DoctorId && t.FromDate <= date && t.ToDate >= date,
            cancellationToken);

        if (onTimeOff)
            throw new InvalidOperationException("الطبيب في إجازة في هذا التاريخ.");

        var duration = service.Duration > 0 ? service.Duration : doctor.SlotMinutes;
        var endAt = dto.StartAt.AddMinutes(duration);

        var hasConflict = await _unitOfWork.Repository<Appointment>().AnyAsync(
            a => a.DoctorId == dto.DoctorId
                 && a.Status != AppointmentStatus.Cancelled
                 && dto.StartAt < a.EndAt
                 && a.StartAt < endAt,
            cancellationToken);

        if (hasConflict)
            throw new InvalidOperationException("هذا الموعد محجوز بالفعل، يرجى اختيار موعد آخر.");

        decimal? receptionPaidAmount = null;
        if (dto.Source == BookingSource.Reception && dto.PaidAmount.HasValue)
        {
            if (dto.PaidAmount.Value < 0m)
                throw new InvalidOperationException("المبلغ المدفوع لا يمكن أن يكون سالباً.");

            if (dto.PaidAmount.Value > service.Price)
                throw new InvalidOperationException("المبلغ المدفوع لا يمكن أن يتجاوز سعر الخدمة.");

            receptionPaidAmount = dto.PaidAmount.Value;
        }

        Appointment appointment;
        Patient patient;
        Invoice invoice;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            patient = await ResolvePatientAsync(dto, cancellationToken);

            if (dto.Source != BookingSource.Reception)
            {
                var activeFutureCount = await _unitOfWork.Repository<Appointment>().CountAsync(
                    a => a.Patient.Phone == patient.Phone
                         && a.StartAt >= DateTime.Now
                         && a.Status != AppointmentStatus.Cancelled
                         && a.Status != AppointmentStatus.Completed,
                    cancellationToken);

                if (activeFutureCount >= 2)
                    throw new InvalidOperationException("عذراً، الحد الأقصى للحجوزات النشطة هو موعدين فقط لنفس رقم الموبايل.");
            }

            var settings = await _unitOfWork.Repository<ClinicSettings>().Query().FirstOrDefaultAsync(cancellationToken);
            var depositEnabled = settings?.DepositEnabled ?? false;
            var depositPercent = settings?.DepositPercent ?? 0m;

            var depositAmount = depositEnabled && !dto.AutoConfirmReception
                ? Math.Round(service.Price * (depositPercent / 100m), 2)
                : 0m;

            var depositStatus = depositAmount > 0 ? DepositStatus.Pending : DepositStatus.NotRequired;

            var initialStatus = dto.ForcePendingWebsiteVerification || depositStatus == DepositStatus.Pending
                ? AppointmentStatus.Pending
                : AppointmentStatus.Confirmed;

            var verificationCode = dto.ForcePendingWebsiteVerification
                ? $"MC-{Random.Shared.Next(100000, 999999)}"
                : null;

            appointment = new Appointment
            {
                DoctorId = doctor.Id,
                PatientId = patient.Id,
                ServiceId = service.Id,
                StartAt = dto.StartAt,
                EndAt = endAt,
                Status = initialStatus,
                ConfirmedAt = initialStatus == AppointmentStatus.Confirmed ? DateTime.UtcNow : null,
                Source = dto.Source,
                VerificationCode = verificationCode,
                DepositAmount = depositAmount,
                DepositStatus = depositStatus,
                DepositMethod = depositStatus == DepositStatus.Pending ? dto.DepositMethod : null,
                BloodPressureSystolic = dto.Source == BookingSource.Reception ? dto.BloodPressureSystolic : null,
                BloodPressureDiastolic = dto.Source == BookingSource.Reception ? dto.BloodPressureDiastolic : null,
                BloodSugar = dto.Source == BookingSource.Reception ? dto.BloodSugar : null,
                TemperatureC = dto.Source == BookingSource.Reception ? dto.TemperatureC : null,
                CreatedAt = DateTime.UtcNow
            };

            invoice = new Invoice
            {
                Appointment = appointment,
                PatientId = patient.Id,
                Total = service.Price,
                Paid = 0m,
                Remaining = service.Price,
                Status = InvoiceStatus.Unpaid,
                IssuedAt = DateTime.UtcNow
            };

            if (dto.Source == BookingSource.Reception && receptionPaidAmount.HasValue)
            {
                var paymentMethod = dto.PaymentMethod ?? PaymentMethod.Cash;
                invoice.ApplyPayment(receptionPaidAmount.Value, paymentMethod, dto.PaymentNote);
            }

            await _unitOfWork.Repository<Appointment>().AddAsync(appointment, cancellationToken);
            await _unitOfWork.Repository<Invoice>().AddAsync(invoice, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        await _realtimeNotifier.NotifyQueueUpdatedAsync(doctor.Id, cancellationToken);

        return MapDto(appointment, doctor, patient, service, invoice);
    }

    public async Task ConfirmAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var appointment = await _unitOfWork.Repository<Appointment>().GetByIdAsync(appointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("الموعد غير موجود.");

        _stateMachine.Transition(appointment, AppointmentStatus.Confirmed);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _realtimeNotifier.NotifyQueueUpdatedAsync(appointment.DoctorId, cancellationToken);
    }

    public async Task<AppointmentDto?> ConfirmByVerificationCodeAsync(string phone, string code, CancellationToken cancellationToken = default)
    {
        await ExpireStalePendingAsync(cancellationToken);

        var normalized = PhoneNormalizer.NormalizeEgyptian(phone);
        var cleanCode = code.Trim().ToUpperInvariant();

        var appointment = await _unitOfWork.Repository<Appointment>().Query()
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Patient)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.VerificationCode == cleanCode && a.Status != AppointmentStatus.Cancelled, cancellationToken);

        if (appointment is null) return null;

        var targetPhone = !string.IsNullOrWhiteSpace(normalized) ? normalized : appointment.Patient.Phone;
        appointment.Patient.Phone = targetPhone;
        appointment.Patient.IsPhoneVerified = true;

        var samePhonePatients = await _unitOfWork.Repository<Patient>().Query()
            .Where(p => p.Phone == targetPhone && p.Id != appointment.PatientId && !p.IsPhoneVerified)
            .ToListAsync(cancellationToken);
        foreach (var samePhonePatient in samePhonePatients)
            samePhonePatient.IsPhoneVerified = true;

        if (appointment.Status == AppointmentStatus.Pending && appointment.DepositStatus != DepositStatus.Pending)
            _stateMachine.Transition(appointment, AppointmentStatus.Confirmed);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _realtimeNotifier.NotifyQueueUpdatedAsync(appointment.DoctorId, cancellationToken);

        return MapDto(appointment, appointment.Doctor, appointment.Patient, appointment.Service);
    }

    public async Task<AppointmentDto> RescheduleAsync(RescheduleAppointmentDto dto, CancellationToken cancellationToken = default)
    {
        var appointment = await _unitOfWork.Repository<Appointment>().Query()
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Patient)
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == dto.AppointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("الموعد غير موجود.");

        var date = DateOnly.FromDateTime(dto.NewStartAt);
        var onTimeOff = await _unitOfWork.Repository<TimeOff>().AnyAsync(
            t => t.DoctorId == appointment.DoctorId && t.FromDate <= date && t.ToDate >= date,
            cancellationToken);

        if (onTimeOff)
            throw new InvalidOperationException("الطبيب في إجازة في التاريخ الجديد.");

        var duration = appointment.Service.Duration > 0 ? appointment.Service.Duration : appointment.Doctor.SlotMinutes;
        var newEnd = dto.NewStartAt.AddMinutes(duration);

        var conflict = await _unitOfWork.Repository<Appointment>().AnyAsync(
            a => a.Id != appointment.Id
                 && a.DoctorId == appointment.DoctorId
                 && a.Status != AppointmentStatus.Cancelled
                 && dto.NewStartAt < a.EndAt
                 && a.StartAt < newEnd,
            cancellationToken);

        if (conflict)
            throw new InvalidOperationException("الموعد الجديد متعارض مع حجز آخر.");

        _stateMachine.Transition(appointment, AppointmentStatus.Confirmed);
        appointment.StartAt = dto.NewStartAt;
        appointment.EndAt = newEnd;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _realtimeNotifier.NotifyQueueUpdatedAsync(appointment.DoctorId, cancellationToken);

        return MapDto(appointment, appointment.Doctor, appointment.Patient, appointment.Service);
    }

    public async Task CancelAsync(CancelAppointmentDto dto, CancellationToken cancellationToken = default)
    {
        var appointment = await _unitOfWork.Repository<Appointment>().GetByIdAsync(dto.AppointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("الموعد غير موجود.");

        _stateMachine.Transition(appointment, AppointmentStatus.Cancelled, dto.CancelReason);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _realtimeNotifier.NotifyQueueUpdatedAsync(appointment.DoctorId, cancellationToken);
    }

    public async Task CheckInAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var appointment = await _unitOfWork.Repository<Appointment>().GetByIdAsync(appointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("الموعد غير موجود.");

        if (appointment.Status == AppointmentStatus.Pending)
            _stateMachine.Transition(appointment, AppointmentStatus.Confirmed);

        _stateMachine.Transition(appointment, AppointmentStatus.CheckedIn);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _realtimeNotifier.NotifyQueueUpdatedAsync(appointment.DoctorId, cancellationToken);
    }

    public async Task StartVisitAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var appointment = await _unitOfWork.Repository<Appointment>().GetByIdAsync(appointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("الموعد غير موجود.");

        if (appointment.Status == AppointmentStatus.Pending)
            _stateMachine.Transition(appointment, AppointmentStatus.Confirmed);

        if (appointment.Status == AppointmentStatus.Confirmed)
            _stateMachine.Transition(appointment, AppointmentStatus.CheckedIn);

        if (appointment.Status == AppointmentStatus.CheckedIn)
            _stateMachine.Transition(appointment, AppointmentStatus.InProgress);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _realtimeNotifier.NotifyQueueUpdatedAsync(appointment.DoctorId, cancellationToken);
    }

    public async Task CompleteVisitAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var appointment = await _unitOfWork.Repository<Appointment>().GetByIdAsync(appointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("الموعد غير موجود.");

        if (appointment.Status == AppointmentStatus.CheckedIn)
            _stateMachine.Transition(appointment, AppointmentStatus.InProgress);

        if (appointment.Status == AppointmentStatus.InProgress)
            _stateMachine.Transition(appointment, AppointmentStatus.Completed);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _realtimeNotifier.NotifyQueueUpdatedAsync(appointment.DoctorId, cancellationToken);
    }

    public async Task ConfirmDepositAsync(int appointmentId, PaymentMethod method, CancellationToken cancellationToken = default)
    {
        var appointment = await _unitOfWork.Repository<Appointment>().Query()
            .Include(a => a.Invoice)
            .FirstOrDefaultAsync(a => a.Id == appointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("الموعد غير موجود.");

        appointment.DepositStatus = DepositStatus.Paid;
        appointment.DepositMethod = method;

        if (appointment.Invoice is not null && appointment.DepositAmount > 0 && appointment.Invoice.Paid < appointment.DepositAmount)
            appointment.Invoice.ApplyPayment(appointment.DepositAmount, method);

        if (appointment.Status == AppointmentStatus.Pending)
            _stateMachine.Transition(appointment, AppointmentStatus.Confirmed);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _realtimeNotifier.NotifyQueueUpdatedAsync(appointment.DoctorId, cancellationToken);
    }

    public async Task WaiveDepositAsync(int appointmentId, string waivedByUserId, CancellationToken cancellationToken = default)
    {
        var appointment = await _unitOfWork.Repository<Appointment>().GetByIdAsync(appointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("الموعد غير موجود.");

        appointment.DepositStatus = DepositStatus.Waived;
        appointment.WaivedByUserId = waivedByUserId;
        appointment.DepositAmount = 0m;

        if (appointment.Status == AppointmentStatus.Pending)
            _stateMachine.Transition(appointment, AppointmentStatus.Confirmed);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _realtimeNotifier.NotifyQueueUpdatedAsync(appointment.DoctorId, cancellationToken);
    }

    public async Task<int?> GetQueuePositionAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        var appointment = await _unitOfWork.Repository<Appointment>().GetByIdAsync(appointmentId, cancellationToken);
        if (appointment is null || appointment.Status is AppointmentStatus.Cancelled or AppointmentStatus.Completed)
            return null;

        var dayStart = appointment.StartAt.Date;
        var dayEnd = dayStart.AddDays(1);

        var orderedToday = await _unitOfWork.Repository<Appointment>().Query()
            .AsNoTracking()
            .Where(a => a.DoctorId == appointment.DoctorId
                        && a.StartAt >= dayStart
                        && a.StartAt < dayEnd
                        && a.Status == AppointmentStatus.CheckedIn)
            .OrderBy(a => a.CheckedInAt ?? a.StartAt)
            .ThenBy(a => a.StartAt)
            .ThenBy(a => a.Id)
            .Select(a => a.Id)
            .ToListAsync(cancellationToken);

        var index = orderedToday.IndexOf(appointmentId);
        return index >= 0 ? index + 1 : null;
    }

    public async Task<ReceptionTodaySummaryDto> GetReceptionTodayBoardAsync(DateOnly date, int? doctorId = null, CancellationToken cancellationToken = default)
    {
        await ExpireStalePendingAsync(cancellationToken);

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var query = _unitOfWork.Repository<Appointment>().Query()
            .AsNoTracking()
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Patient)
            .Include(a => a.Service)
            .Include(a => a.Invoice)
            .Where(a => a.StartAt >= dayStart && a.StartAt < dayEnd);

        if (doctorId.HasValue)
            query = query.Where(a => a.DoctorId == doctorId.Value);

        var list = await query.OrderBy(a => a.StartAt).ThenBy(a => a.Id).ToListAsync(cancellationToken);

        var checkedInQueueIds = list
            .Where(a => a.Status == AppointmentStatus.CheckedIn)
            .OrderBy(a => a.CheckedInAt ?? a.StartAt)
            .ThenBy(a => a.StartAt)
            .ThenBy(a => a.Id)
            .Select(a => a.Id)
            .ToList();

        var moneyCollectedToday = await _unitOfWork.Repository<Invoice>().Query()
            .AsNoTracking()
            .Where(i => i.PaidAt >= dayStart && i.PaidAt < dayEnd)
            .SumAsync(i => (decimal?)i.Paid, cancellationToken) ?? 0m;

        ReceptionBoardItemDto MapBoardItem(Appointment a)
        {
            var queueIdx = checkedInQueueIds.IndexOf(a.Id);
            return new ReceptionBoardItemDto
            {
                AppointmentId = a.Id,
                DoctorId = a.DoctorId,
                DoctorName = a.Doctor.User.FullName,
                PatientId = a.PatientId,
                PatientName = a.Patient.FullName,
                PatientPhone = a.Patient.Phone,
                IsPhoneVerified = a.Patient.IsPhoneVerified,
                ServiceName = a.Service.Name,
                StartAt = a.StartAt,
                Status = a.Status,
                Source = a.Source,
                QueuePosition = queueIdx >= 0 ? queueIdx + 1 : null,
                CheckedInAt = a.CheckedInAt,
                DepositAmount = a.DepositAmount,
                DepositStatus = a.DepositStatus,
                DepositMethod = a.DepositMethod,
                InvoiceTotal = a.Invoice?.Total ?? a.Service.Price,
                InvoicePaid = a.Invoice?.Paid ?? 0m,
                InvoiceRemaining = a.Invoice?.Remaining ?? a.Service.Price,
                InvoiceMethod = a.Invoice?.Method,
                InvoiceStatus = a.Invoice?.Status ?? InvoiceStatus.Unpaid,
                InvoicePaidAt = a.Invoice?.PaidAt,
                InvoiceNote = a.Invoice?.Note
            };
        }

        var pendingItems = list
            .Where(a => a.Status == AppointmentStatus.Pending)
            .Select(MapBoardItem)
            .ToList();

        var mainItems = list
            .Where(a => a.Status != AppointmentStatus.Pending)
            .Select(MapBoardItem)
            .ToList();

        return new ReceptionTodaySummaryDto
        {
            Date = date,
            TodayBookings = list.Count(a => a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.Pending),
            CheckedInCount = list.Count(a => a.Status is AppointmentStatus.CheckedIn or AppointmentStatus.InProgress),
            RemainingCount = list.Count(a => a.Status is AppointmentStatus.Confirmed or AppointmentStatus.CheckedIn),
            MoneyCollectedToday = moneyCollectedToday,
            PendingItems = pendingItems,
            Items = mainItems
        };
    }

    public async Task<int> ExpireStalePendingAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _unitOfWork.Repository<ClinicSettings>().Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var expiryMinutes = settings?.PendingExpiryMinutes > 0 ? settings.PendingExpiryMinutes : 60;
        var cutoffUtc = DateTime.UtcNow.AddMinutes(-expiryMinutes);

        var stalePending = await _unitOfWork.Repository<Appointment>().Query()
            .Where(a => a.Status == AppointmentStatus.Pending && a.CreatedAt <= cutoffUtc)
            .ToListAsync(cancellationToken);

        if (stalePending.Count == 0)
            return 0;

        foreach (var appt in stalePending)
        {
            _stateMachine.Transition(appt, AppointmentStatus.Cancelled, "انتهت مهلة تأكيد الحجز المعلق تلقائياً");
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var docId in stalePending.Select(a => a.DoctorId).Distinct())
        {
            await _realtimeNotifier.NotifyQueueUpdatedAsync(docId, cancellationToken);
        }

        return stalePending.Count;
    }

    private async Task<Patient> ResolvePatientAsync(BookAppointmentDto dto, CancellationToken cancellationToken)
    {
        if (dto.PatientId.HasValue && dto.PatientId.Value > 0)
        {
            return await _unitOfWork.Repository<Patient>().GetByIdAsync(dto.PatientId.Value, cancellationToken)
                ?? throw new KeyNotFoundException("المريض غير موجود.");
        }

        var normalizedPhone = PhoneNormalizer.NormalizeEgyptian(dto.Phone);
        var trimmedName = dto.PatientName?.Trim() ?? string.Empty;

        var candidates = await _unitOfWork.Repository<Patient>().Query()
            .Where(p => p.Phone == normalizedPhone)
            .ToListAsync(cancellationToken);

        var isPhoneAlreadyVerified = dto.Source == BookingSource.WhatsApp || candidates.Any(p => p.IsPhoneVerified);
        if (dto.Source == BookingSource.WhatsApp)
        {
            foreach (var c in candidates)
            {
                if (!c.IsPhoneVerified)
                    c.IsPhoneVerified = true;
            }
        }

        var existing = string.IsNullOrWhiteSpace(trimmedName)
            ? null
            : candidates.FirstOrDefault(p =>
                string.Equals(p.FullName.Trim(), trimmedName, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            if (isPhoneAlreadyVerified && !existing.IsPhoneVerified)
                existing.IsPhoneVerified = true;
            if (dto.Source == BookingSource.Reception)
            {
                if (dto.Age.HasValue)
                    existing.Age = dto.Age.Value;
                if (!string.IsNullOrWhiteSpace(dto.Gender))
                    existing.Gender = dto.Gender.Trim();
                if (!string.IsNullOrWhiteSpace(dto.ChronicConditions))
                    existing.ChronicConditions = dto.ChronicConditions.Trim();
            }
            return existing;
        }

        var patient = new Patient
        {
            Phone = normalizedPhone,
            FullName = string.IsNullOrWhiteSpace(trimmedName) ? "مريض" : trimmedName,
            Age = dto.Source == BookingSource.Reception ? dto.Age : null,
            Gender = dto.Source == BookingSource.Reception && !string.IsNullOrWhiteSpace(dto.Gender) ? dto.Gender.Trim() : null,
            ChronicConditions = dto.Source == BookingSource.Reception && !string.IsNullOrWhiteSpace(dto.ChronicConditions) ? dto.ChronicConditions.Trim() : null,
            IsPhoneVerified = isPhoneAlreadyVerified
        };
        await _unitOfWork.Repository<Patient>().AddAsync(patient, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return patient;
    }

    private static AppointmentDto MapDto(Appointment a, Doctor d, Patient p, Service s, Invoice? invoice = null) => new()
    {
        Id = a.Id,
        DoctorId = d.Id,
        DoctorName = d.User.FullName,
        Specialty = d.Specialty,
        PatientId = p.Id,
        PatientName = p.FullName,
        PatientPhone = p.Phone,
        ServiceId = s.Id,
        ServiceName = s.Name,
        ServicePrice = s.Price,
        StartAt = a.StartAt,
        EndAt = a.EndAt,
        Status = a.Status,
        Source = a.Source,
        VerificationCode = a.VerificationCode,
        DepositAmount = a.DepositAmount,
        DepositStatus = a.DepositStatus,
        DepositMethod = a.DepositMethod,
        ConfirmedAt = a.ConfirmedAt,
        CheckedInAt = a.CheckedInAt,
        CancelReason = a.CancelReason,
        InvoiceId = invoice?.Id,
        InvoiceTotal = invoice?.Total ?? s.Price,
        InvoicePaid = invoice?.Paid ?? 0m,
        InvoiceRemaining = invoice?.Remaining ?? s.Price,
        InvoiceMethod = invoice?.Method,
        InvoiceStatus = invoice?.Status ?? InvoiceStatus.Unpaid,
        InvoiceNote = invoice?.Note
    };
}
