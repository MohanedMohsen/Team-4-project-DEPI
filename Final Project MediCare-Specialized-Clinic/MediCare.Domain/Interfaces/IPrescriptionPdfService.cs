using MediCare.Domain.Entities;

namespace MediCare.Domain.Interfaces;

public interface IPrescriptionPdfService
{
    byte[] Render(Prescription prescription, ClinicSettings settings);
}
