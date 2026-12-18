namespace MediCare.Domain.Entities;

public class PrescriptionItem
{
    public int Id { get; set; }
    public int PrescriptionId { get; set; }
    public int DrugId { get; set; }
    public string Dose { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public int DurationDays { get; set; }
    public string Instructions { get; set; } = string.Empty;

    public Prescription Prescription { get; set; } = null!;
    public Drug Drug { get; set; } = null!;
}
