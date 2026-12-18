using MediCare.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Infrastructure.Persistence.Configurations;

public class MedicalAndDrugsConfiguration :
    IEntityTypeConfiguration<Visit>,
    IEntityTypeConfiguration<Attachment>,
    IEntityTypeConfiguration<Prescription>,
    IEntityTypeConfiguration<PrescriptionItem>,
    IEntityTypeConfiguration<DosageForm>,
    IEntityTypeConfiguration<DrugBrand>,
    IEntityTypeConfiguration<Drug>
{
    public void Configure(EntityTypeBuilder<Visit> builder)
    {
        builder.ToTable("Visits");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.VoiceNotePath).HasMaxLength(1000);
        builder.HasIndex(x => x.AppointmentId).IsUnique();

        builder.HasOne(x => x.Patient)
            .WithMany(p => p.Visits)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.Visits)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Appointment)
            .WithOne(a => a.Visit)
            .HasForeignKey<Visit>(x => x.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable("Attachments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.BlobUrl).HasMaxLength(1000).IsRequired();

        builder.HasOne(x => x.Visit)
            .WithMany(v => v.Attachments)
            .HasForeignKey(x => x.VisitId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<Prescription> builder)
    {
        builder.ToTable("Prescriptions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Notes).HasMaxLength(2000);

        builder.HasOne(x => x.Visit)
            .WithMany(v => v.Prescriptions)
            .HasForeignKey(x => x.VisitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.Prescriptions)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Patient)
            .WithMany(p => p.Prescriptions)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<PrescriptionItem> builder)
    {
        builder.ToTable("PrescriptionItems");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Dose).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Frequency).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Instructions).HasMaxLength(500);

        builder.HasOne(x => x.Prescription)
            .WithMany(p => p.Items)
            .HasForeignKey(x => x.PrescriptionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Drug)
            .WithMany(d => d.PrescriptionItems)
            .HasForeignKey(x => x.DrugId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<DosageForm> builder)
    {
        builder.ToTable("DosageForms");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.NameEn).HasMaxLength(50).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(50).IsRequired();
    }

    public void Configure(EntityTypeBuilder<DrugBrand> builder)
    {
        builder.ToTable("DrugBrands");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.NameEn).HasMaxLength(250).IsRequired();
        builder.Property(x => x.NameAr).HasMaxLength(250);
        builder.Property(x => x.SearchNameAr).HasMaxLength(250);
        builder.Property(x => x.Company).HasMaxLength(500);
        builder.Property(x => x.Description).HasMaxLength(500);
    }

    public void Configure(EntityTypeBuilder<Drug> builder)
    {
        builder.ToTable("Drugs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Concentration).HasMaxLength(150);
        builder.Property(x => x.FullNameEn).HasMaxLength(500).IsRequired();
        builder.Property(x => x.FullNameAr).HasMaxLength(500);
        builder.Property(x => x.Barcode).HasMaxLength(100);
        builder.Property(x => x.Price).HasMaxLength(50);

        builder.HasOne(x => x.Brand)
            .WithMany(b => b.Drugs)
            .HasForeignKey(x => x.BrandId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.DosageForm)
            .WithMany(f => f.Drugs)
            .HasForeignKey(x => x.DosageFormId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.CustomDrugs)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
