namespace MediCare.Application.DTOs;

public class SaveVisitDto
{
    public int AppointmentId { get; set; }
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }
    public string? VoiceNotePath { get; set; }
}

public class PrescriptionItemInputDto
{
    public int DrugId { get; set; }
    public string Dose { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public int DurationDays { get; set; }
    public string Instructions { get; set; } = string.Empty;
}

public class CreatePrescriptionDto
{
    public int VisitId { get; set; }
    public string? Notes { get; set; }
    public List<PrescriptionItemInputDto> Items { get; set; } = new();
}

public class QuickAddCustomDrugDto
{
    public int DoctorId { get; set; }
    public string BrandNameEn { get; set; } = string.Empty;
    public string? BrandNameAr { get; set; }
    public int DosageFormId { get; set; }
    public string? Concentration { get; set; }
    public string? Price { get; set; }
}

public class DrugBrandDto
{
    public int Id { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? ActiveIngredient { get; set; }
    public string? Company { get; set; }
}

public class DosageFormDto
{
    public int Id { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
}

public class DrugOptionDto
{
    public int Id { get; set; }
    public int BrandId { get; set; }
    public int DosageFormId { get; set; }
    public string? Concentration { get; set; }
    public string FullNameEn { get; set; } = string.Empty;
    public string? FullNameAr { get; set; }
    public string? Price { get; set; }
    public bool IsCustom { get; set; }
}

public class PatientTimelineItemDto
{
    public int VisitId { get; set; }
    public int AppointmentId { get; set; }
    public DateTime VisitDate { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string? Diagnosis { get; set; }
    public string? Notes { get; set; }
    public string? VoiceNotePath { get; set; }
    public List<PrescriptionViewDto> Prescriptions { get; set; } = new();
    public List<string> AttachmentNames { get; set; } = new();
}

public class PrescriptionViewDto
{
    public int PrescriptionId { get; set; }
    public DateTime IssuedAt { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public List<PrescriptionItemViewDto> Items { get; set; } = new();
}

public class PrescriptionItemViewDto
{
    public int DrugId { get; set; }
    public string DrugNameEn { get; set; } = string.Empty;
    public string? DrugNameAr { get; set; }
    public string? DosageFormAr { get; set; }
    public string? Concentration { get; set; }
    public string Dose { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty;
    public int DurationDays { get; set; }
    public string Instructions { get; set; } = string.Empty;
}
