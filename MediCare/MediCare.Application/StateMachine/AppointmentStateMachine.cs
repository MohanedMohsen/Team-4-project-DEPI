using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;

namespace MediCare.Application.StateMachine;

public class AppointmentStateMachine : IAppointmentStateMachine
{
    private static readonly Dictionary<AppointmentStatus, HashSet<AppointmentStatus>> Transitions = new()
    {
        [AppointmentStatus.Pending] =
        [
            AppointmentStatus.Confirmed,
            AppointmentStatus.Cancelled
        ],
        [AppointmentStatus.Confirmed] =
        [
            AppointmentStatus.Confirmed,
            AppointmentStatus.CheckedIn,
            AppointmentStatus.Cancelled
        ],
        [AppointmentStatus.CheckedIn] =
        [
            AppointmentStatus.InProgress,
            AppointmentStatus.Cancelled
        ],
        [AppointmentStatus.InProgress] =
        [
            AppointmentStatus.Completed,
            AppointmentStatus.Cancelled
        ],
        [AppointmentStatus.Completed] = [],
        [AppointmentStatus.Cancelled] = []
    };

    public bool CanTransition(AppointmentStatus from, AppointmentStatus to)
        => Transitions.TryGetValue(from, out var allowed) && allowed.Contains(to);

    public void Transition(Appointment appointment, AppointmentStatus to, string? cancelReason = null)
    {
        if (!CanTransition(appointment.Status, to))
            throw new InvalidOperationException($"انتقال غير مسموح لحالة الموعد من {appointment.Status} إلى {to}.");

        appointment.Status = to;

        if (to == AppointmentStatus.Confirmed && appointment.ConfirmedAt is null)
            appointment.ConfirmedAt = DateTime.UtcNow;

        if (to == AppointmentStatus.CheckedIn && appointment.CheckedInAt is null)
            appointment.CheckedInAt = DateTime.UtcNow;

        if (to == AppointmentStatus.Cancelled)
            appointment.CancelReason = string.IsNullOrWhiteSpace(cancelReason) ? "تم الإلغاء" : cancelReason.Trim();
    }
}
