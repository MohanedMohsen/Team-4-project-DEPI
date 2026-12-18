namespace MediCare.Domain.Entities;

public class AuditLog
{
    public int Id { get; set; }
    public string? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Entity { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? OldJson { get; set; }
    public string? NewJson { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;

    public ApplicationUser? User { get; set; }
}
