namespace MediCare.Domain.Entities;

public class Receptionist
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public DateOnly HireDate { get; set; }

    public ApplicationUser User { get; set; } = null!;
}
