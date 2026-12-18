using MediCare.Domain.Enums;

namespace MediCare.Domain.Entities;

public class Appointment
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public int PatientId { get; set; }
    public int ServiceId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public BookingSource Source { get; set; } = BookingSource.Web;
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public string? CancelReason { get; set; }
    public string? VerificationCode { get; set; }
    public decimal DepositAmount { get; set; }
    public DepositStatus DepositStatus { get; set; } = DepositStatus.NotRequired;
    public string? WaivedByUserId { get; set; }
    public PaymentMethod? DepositMethod { get; set; }
    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public decimal? BloodSugar { get; set; }
    public decimal? TemperatureC { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Doctor Doctor { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Service Service { get; set; } = null!;
    public ApplicationUser? WaivedByUser { get; set; }
    public Visit? Visit { get; set; }
    public Invoice? Invoice { get; set; }
    public ICollection<WhatsAppMessage> WhatsAppMessages { get; set; } = new List<WhatsAppMessage>();
}
