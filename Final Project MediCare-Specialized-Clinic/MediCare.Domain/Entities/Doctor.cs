namespace MediCare.Domain.Entities;

public class Doctor
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public int AvgConsultMinutes { get; set; } = 15;
    public int SlotMinutes { get; set; } = 15;
    public string WhatsAppPhone { get; set; } = string.Empty;
    public bool IsPublic { get; set; } = true;
    public string? ProfileImagePath { get; set; }
    public string? SignaturePath { get; set; }
    public string? PrescriptionTemplatePath { get; set; }
    public int TemplateTopMm { get; set; } = 40;
    public int TemplateBottomMm { get; set; } = 35;
    public int TemplateSideMm { get; set; } = 15;
    public bool TemplateHasSignature { get; set; }

    public ApplicationUser User { get; set; } = null!;
    public ICollection<WorkingHour> WorkingHours { get; set; } = new List<WorkingHour>();
    public ICollection<TimeOff> TimeOffs { get; set; } = new List<TimeOff>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
    public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
    public ICollection<Drug> CustomDrugs { get; set; } = new List<Drug>();
}
