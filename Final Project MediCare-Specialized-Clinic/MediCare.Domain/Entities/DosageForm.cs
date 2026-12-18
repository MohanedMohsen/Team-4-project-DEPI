namespace MediCare.Domain.Entities;

public class DosageForm
{
    public int Id { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;

    public ICollection<Drug> Drugs { get; set; } = new List<Drug>();
}
