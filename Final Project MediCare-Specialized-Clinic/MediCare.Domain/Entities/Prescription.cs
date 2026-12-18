namespace MediCare.Domain.Entities;

public class Prescription
{
    public int Id { get; set; }
    public int VisitId { get; set; }
    public int DoctorId { get; set; }
    public int PatientId { get; set; }
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }

    public Visit Visit { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public ICollection<PrescriptionItem> Items { get; set; } = new List<PrescriptionItem>();
}
