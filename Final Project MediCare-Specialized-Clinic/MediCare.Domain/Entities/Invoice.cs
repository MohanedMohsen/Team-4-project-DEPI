using MediCare.Domain.Enums;

namespace MediCare.Domain.Entities;

public class Invoice
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public int PatientId { get; set; }
    public decimal Total { get; set; }
    public decimal Paid { get; set; }
    public decimal Remaining { get; set; }
    public PaymentMethod? Method { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Unpaid;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
    public string? Note { get; set; }

    public Appointment Appointment { get; set; } = null!;
    public Patient Patient { get; set; } = null!;

    public void ApplyPayment(decimal amount, PaymentMethod method, string? note = null)
    {
        Paid += amount;
        Remaining = Math.Max(0, Total - Paid);
        Method = method;
        PaidAt = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(note))
        {
            var trimmed = note.Trim();
            Note = string.IsNullOrWhiteSpace(Note) ? trimmed : $"{Note} | {trimmed}";
        }
        Status = Remaining <= 0 ? InvoiceStatus.Paid : (Paid > 0 ? InvoiceStatus.Partial : InvoiceStatus.Unpaid);
    }
}
