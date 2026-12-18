namespace MediCare.Domain.Entities;

public class WorkingHour
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public int DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public TimeOnly? BreakStart { get; set; }
    public TimeOnly? BreakEnd { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public bool Overlaps(WorkingHour other)
    {
        if (DoctorId != other.DoctorId || DayOfWeek != other.DayOfWeek)
            return false;

        return StartTime < other.EndTime && other.StartTime < EndTime;
    }
}
