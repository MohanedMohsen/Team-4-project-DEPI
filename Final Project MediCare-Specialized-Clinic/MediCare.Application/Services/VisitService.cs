using MediCare.Application.DTOs;
using MediCare.Application.Interfaces;
using MediCare.Domain.Entities;
using MediCare.Domain.Enums;
using MediCare.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Application.Services;

public class VisitService : IVisitService
{
    private readonly IUnitOfWork _unitOfWork;

    public VisitService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Visit> SaveVisitAsync(SaveVisitDto dto, CancellationToken cancellationToken = default)
    {
        var appointment = await _unitOfWork.Repository<Appointment>().GetByIdAsync(dto.AppointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("الموعد غير موجود.");

        var existing = await _unitOfWork.Repository<Visit>()
            .FirstOrDefaultAsync(v => v.AppointmentId == dto.AppointmentId, cancellationToken);

        if (existing is null)
        {
            existing = new Visit
            {
                AppointmentId = appointment.Id,
                PatientId = appointment.PatientId,
                DoctorId = appointment.DoctorId,
                Diagnosis = string.IsNullOrWhiteSpace(dto.Diagnosis) ? null : dto.Diagnosis.Trim(),
                Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
                VoiceNotePath = dto.VoiceNotePath,
                CreatedAt = DateTime.UtcNow
            };
            await _unitOfWork.Repository<Visit>().AddAsync(existing, cancellationToken);
        }
        else
        {
            existing.Diagnosis = string.IsNullOrWhiteSpace(dto.Diagnosis) ? null : dto.Diagnosis.Trim();
            existing.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
            if (!string.IsNullOrWhiteSpace(dto.VoiceNotePath))
                existing.VoiceNotePath = dto.VoiceNotePath;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return existing;
    }

    public async Task<Prescription> CreatePrescriptionAsync(CreatePrescriptionDto dto, CancellationToken cancellationToken = default)
    {
        var visit = await _unitOfWork.Repository<Visit>().GetByIdAsync(dto.VisitId, cancellationToken)
            ?? throw new KeyNotFoundException("الزيارة غير موجودة.");

        var prescription = new Prescription
        {
            VisitId = visit.Id,
            DoctorId = visit.DoctorId,
            PatientId = visit.PatientId,
            IssuedAt = DateTime.UtcNow,
            Notes = dto.Notes,
            Items = dto.Items.Select(i => new PrescriptionItem
            {
                DrugId = i.DrugId,
                Dose = i.Dose,
                Frequency = i.Frequency,
                DurationDays = i.DurationDays,
                Instructions = i.Instructions
            }).ToList()
        };

        await _unitOfWork.Repository<Prescription>().AddAsync(prescription, cancellationToken);

        var drugIds = dto.Items.Select(i => i.DrugId).Distinct().ToList();
        var brandIds = await _unitOfWork.Repository<Drug>().Query()
            .Where(d => drugIds.Contains(d.Id))
            .Select(d => d.BrandId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var brands = await _unitOfWork.Repository<DrugBrand>().Query()
            .Where(b => brandIds.Contains(b.Id))
            .ToListAsync(cancellationToken);

        foreach (var brand in brands)
            brand.UsageCount += 1;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return prescription;
    }

    public async Task<IReadOnlyList<PatientTimelineItemDto>> GetPatientTimelineAsync(int patientId, CancellationToken cancellationToken = default)
    {
        var visits = await _unitOfWork.Repository<Visit>().Query()
            .AsNoTracking()
            .Include(v => v.Doctor).ThenInclude(d => d.User)
            .Include(v => v.Attachments)
            .Include(v => v.Prescriptions).ThenInclude(p => p.Items).ThenInclude(i => i.Drug).ThenInclude(d => d.DosageForm)
            .Where(v => v.PatientId == patientId)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync(cancellationToken);

        return visits.Select(v => new PatientTimelineItemDto
        {
            VisitId = v.Id,
            AppointmentId = v.AppointmentId,
            VisitDate = v.CreatedAt,
            DoctorName = v.Doctor.User.FullName,
            Specialty = v.Doctor.Specialty,
            Diagnosis = v.Diagnosis,
            Notes = v.Notes,
            VoiceNotePath = v.VoiceNotePath,
            AttachmentNames = v.Attachments.Select(a => a.FileName).ToList(),
            Prescriptions = v.Prescriptions.Select(p => new PrescriptionViewDto
            {
                PrescriptionId = p.Id,
                IssuedAt = p.IssuedAt,
                DoctorName = v.Doctor.User.FullName,
                Notes = p.Notes,
                Items = p.Items.Select(i => new PrescriptionItemViewDto
                {
                    DrugId = i.DrugId,
                    DrugNameEn = i.Drug.FullNameEn,
                    DrugNameAr = i.Drug.FullNameAr,
                    DosageFormAr = i.Drug.DosageForm.NameAr,
                    Concentration = i.Drug.Concentration,
                    Dose = i.Dose,
                    Frequency = i.Frequency,
                    DurationDays = i.DurationDays,
                    Instructions = i.Instructions
                }).ToList()
            }).ToList()
        }).ToList();
    }

    public async Task<IReadOnlyList<DrugBrandDto>> SearchBrandsAsync(string term, int take = 20, CancellationToken cancellationToken = default)
    {
        var query = _unitOfWork.Repository<DrugBrand>().Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim();
            query = query.Where(b =>
                b.NameEn.Contains(t)
                || (b.NameAr != null && b.NameAr.Contains(t))
                || (b.SearchNameAr != null && b.SearchNameAr.Contains(t))
                || (b.ActiveIngredient != null && b.ActiveIngredient.Contains(t)));
        }

        return await query
            .OrderByDescending(b => b.UsageCount)
            .ThenBy(b => b.NameEn)
            .Take(take)
            .Select(b => new DrugBrandDto
            {
                Id = b.Id,
                NameEn = b.NameEn,
                NameAr = b.NameAr,
                ActiveIngredient = b.ActiveIngredient,
                Company = b.Company
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DosageFormDto>> GetDosageFormsForBrandAsync(int brandId, CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.Repository<Drug>().Query()
            .AsNoTracking()
            .Where(d => d.BrandId == brandId)
            .Select(d => d.DosageForm)
            .Distinct()
            .OrderBy(f => f.NameAr)
            .Select(f => new DosageFormDto
            {
                Id = f.Id,
                NameEn = f.NameEn,
                NameAr = f.NameAr
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DrugOptionDto>> GetDrugsForBrandAndFormAsync(
        int brandId, int dosageFormId, int? doctorId = null, CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.Repository<Drug>().Query()
            .AsNoTracking()
            .Where(d => d.BrandId == brandId
                        && d.DosageFormId == dosageFormId
                        && (!d.IsCustom || d.DoctorId == null || d.DoctorId == doctorId))
            .OrderBy(d => d.Concentration)
            .ThenBy(d => d.FullNameEn)
            .Select(d => new DrugOptionDto
            {
                Id = d.Id,
                BrandId = d.BrandId,
                DosageFormId = d.DosageFormId,
                Concentration = d.Concentration,
                FullNameEn = d.FullNameEn,
                FullNameAr = d.FullNameAr,
                Price = d.Price,
                IsCustom = d.IsCustom
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<DrugOptionDto> QuickAddCustomDrugAsync(QuickAddCustomDrugDto dto, CancellationToken cancellationToken = default)
    {
        var dosageForm = await _unitOfWork.Repository<DosageForm>().GetByIdAsync(dto.DosageFormId, cancellationToken)
            ?? throw new KeyNotFoundException("الشكل الدوائي غير موجود.");

        var brandNameEn = dto.BrandNameEn.Trim();
        var brand = await _unitOfWork.Repository<DrugBrand>()
            .FirstOrDefaultAsync(b => b.NameEn == brandNameEn, cancellationToken);

        if (brand is null)
        {
            brand = new DrugBrand
            {
                NameEn = brandNameEn,
                NameAr = string.IsNullOrWhiteSpace(dto.BrandNameAr) ? brandNameEn : dto.BrandNameAr.Trim(),
                SearchNameAr = string.IsNullOrWhiteSpace(dto.BrandNameAr) ? brandNameEn : dto.BrandNameAr.Trim(),
                UsageCount = 1
            };
            await _unitOfWork.Repository<DrugBrand>().AddAsync(brand, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var conc = string.IsNullOrWhiteSpace(dto.Concentration) ? null : dto.Concentration.Trim();
        var fullNameEn = string.Join(" ", new[] { brand.NameEn, dosageForm.NameEn, conc }.Where(s => !string.IsNullOrWhiteSpace(s)));
        var fullNameAr = string.Join(" ", new[] { brand.NameAr ?? brand.NameEn, dosageForm.NameAr, conc }.Where(s => !string.IsNullOrWhiteSpace(s)));

        var nextDrugId = (await _unitOfWork.Repository<Drug>().Query().MaxAsync(d => (int?)d.Id, cancellationToken) ?? 0) + 1;

        var drug = new Drug
        {
            Id = nextDrugId,
            BrandId = brand.Id,
            DosageFormId = dosageForm.Id,
            Concentration = conc,
            FullNameEn = fullNameEn,
            FullNameAr = fullNameAr,
            Price = dto.Price,
            IsCustom = true,
            DoctorId = dto.DoctorId
        };

        await _unitOfWork.Repository<Drug>().AddAsync(drug, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new DrugOptionDto
        {
            Id = drug.Id,
            BrandId = drug.BrandId,
            DosageFormId = drug.DosageFormId,
            Concentration = drug.Concentration,
            FullNameEn = drug.FullNameEn,
            FullNameAr = drug.FullNameAr,
            Price = drug.Price,
            IsCustom = drug.IsCustom
        };
    }

    public async Task<Attachment> AddAttachmentAsync(
        int visitId, string fileName, string blobUrl, AttachmentKind kind, CancellationToken cancellationToken = default)
    {
        var attachment = new Attachment
        {
            VisitId = visitId,
            FileName = fileName,
            BlobUrl = blobUrl,
            Kind = kind
        };

        await _unitOfWork.Repository<Attachment>().AddAsync(attachment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return attachment;
    }
}
