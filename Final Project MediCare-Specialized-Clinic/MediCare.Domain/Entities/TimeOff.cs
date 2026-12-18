namespace MediCare.Domain.Entities;

public class TimeOff
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string Reason { get; set; } = string.Empty;

    public Doctor Doctor { get; set; } = null!;
}
