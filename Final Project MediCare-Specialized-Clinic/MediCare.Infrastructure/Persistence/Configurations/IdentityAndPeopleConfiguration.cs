using MediCare.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Infrastructure.Persistence.Configurations;

public class IdentityAndPeopleConfiguration :
    IEntityTypeConfiguration<ApplicationUser>,
    IEntityTypeConfiguration<Doctor>,
    IEntityTypeConfiguration<Receptionist>,
    IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.PreferredLanguage).HasMaxLength(10).IsRequired();
    }

    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Specialty).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Bio).HasMaxLength(2000);
        builder.Property(x => x.WhatsAppPhone).HasMaxLength(20);
        builder.Property(x => x.ProfileImagePath).HasMaxLength(500);
        builder.Property(x => x.SignaturePath).HasMaxLength(500);
        builder.Property(x => x.PrescriptionTemplatePath).HasMaxLength(500);

        builder.HasOne(x => x.User)
            .WithOne(u => u.Doctor)
            .HasForeignKey<Doctor>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<Receptionist> builder)
    {
        builder.ToTable("Receptionists");
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.User)
            .WithOne(u => u.Receptionist)
            .HasForeignKey<Receptionist>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("Patients");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        builder.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Gender).HasMaxLength(20);
        builder.Property(x => x.BloodType).HasMaxLength(10);
        builder.Property(x => x.Allergies).HasMaxLength(1000);
        builder.Property(x => x.ChronicConditions).HasMaxLength(1000);

        builder.HasIndex(x => x.Phone);

        builder.HasOne(x => x.GuardianPatient)
            .WithMany(p => p.Dependents)
            .HasForeignKey(x => x.GuardianPatientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
