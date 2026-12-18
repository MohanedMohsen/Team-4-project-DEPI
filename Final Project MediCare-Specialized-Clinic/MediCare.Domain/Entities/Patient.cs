namespace MediCare.Domain.Entities;

public class Patient
{
    public int Id { get; set; }
    public string Phone { get; set; } = string.Empty;
    public bool IsPhoneVerified { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public string? BloodType { get; set; }
    public string? Allergies { get; set; }
    public string? ChronicConditions { get; set; }
    public int? GuardianPatientId { get; set; }

    public Patient? GuardianPatient { get; set; }
    public ICollection<Patient> Dependents { get; set; } = new List<Patient>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
    public ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}
