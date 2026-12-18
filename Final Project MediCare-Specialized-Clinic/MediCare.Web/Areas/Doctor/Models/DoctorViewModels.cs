using MediCare.Application.DTOs;
using MediCare.Domain.Entities;

namespace MediCare.Web.Areas.Doctor.Models;

public class DoctorDashboardVm
{
    public Domain.Entities.Doctor Doctor { get; set; } = null!;
    public DateOnly SelectedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public List<Appointment> TodayAppointments { get; set; } = new();
    public List<Appointment> TodayCompletedAppointments { get; set; } = new();
    public int CheckedInCount { get; set; }
    public int CompletedCount { get; set; }
    public Dictionary<string, int> AppointmentCountsByDate { get; set; } = new();
}

public class VisitWorkspaceVm
{
    public Appointment Appointment { get; set; } = null!;
    public Visit? Visit { get; set; }
    public List<Prescription> Prescriptions { get; set; } = new();
    public IReadOnlyList<PatientTimelineItemDto> Timeline { get; set; } = [];
    public IReadOnlyList<DosageForm> DosageForms { get; set; } = [];
}

public class SavePrescriptionFormVm
{
    public int AppointmentId { get; set; }
    public int VisitId { get; set; }
    public string? Diagnosis { get; set; }
    public string? VisitNotes { get; set; }
    public string? Notes { get; set; }
    public List<PrescriptionItemInputDto> Items { get; set; } = new();
}

public class FinishVisitFormVm
{
    public int AppointmentId { get; set; }
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }
    public string? PrescriptionNotes { get; set; }
    public List<PrescriptionItemInputDto> Items { get; set; } = new();
}
