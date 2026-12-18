namespace MediCare.Domain.Entities;

public class Visit
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public int DoctorId { get; set; }
    public int AppointmentId { get; set; }
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }
    public string? VoiceNotePath { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Patient Patient { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Appointment Appointment { get; set; } = null!;
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
    public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
}
