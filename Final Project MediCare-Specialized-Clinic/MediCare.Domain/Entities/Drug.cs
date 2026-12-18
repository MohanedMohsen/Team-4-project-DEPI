namespace MediCare.Domain.Entities;

public class Drug
{
    public int Id { get; set; }
    public int BrandId { get; set; }
    public int DosageFormId { get; set; }
    public string? Concentration { get; set; }
    public string FullNameEn { get; set; } = string.Empty;
    public string? FullNameAr { get; set; }
    public string? Barcode { get; set; }
    public string? Price { get; set; }
    public bool IsCustom { get; set; }
    public int? DoctorId { get; set; }

    public DrugBrand Brand { get; set; } = null!;
    public DosageForm DosageForm { get; set; } = null!;
    public Doctor? Doctor { get; set; }
    public ICollection<PrescriptionItem> PrescriptionItems { get; set; } = new List<PrescriptionItem>();
}
