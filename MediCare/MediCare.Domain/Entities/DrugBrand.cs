namespace MediCare.Domain.Entities;

public class DrugBrand
{
    public int Id { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? SearchNameAr { get; set; }
    public string? ActiveIngredient { get; set; }
    public string? Company { get; set; }
    public string? Description { get; set; }
    public string? Uses { get; set; }
    public int UsageCount { get; set; }

    public ICollection<Drug> Drugs { get; set; } = new List<Drug>();
}
