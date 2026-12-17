using MediCare.Domain.Entities;
using MediCare.Domain.Enums;

namespace MediCare.Domain.Interfaces;

public interface IAppointmentStateMachine
{
    bool CanTransition(AppointmentStatus from, AppointmentStatus to);
    void Transition(Appointment appointment, AppointmentStatus to, string? cancelReason = null);
}
