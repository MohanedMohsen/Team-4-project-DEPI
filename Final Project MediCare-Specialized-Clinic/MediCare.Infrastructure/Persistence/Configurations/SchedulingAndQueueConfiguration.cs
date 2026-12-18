using MediCare.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Infrastructure.Persistence.Configurations;

public class SchedulingAndQueueConfiguration :
    IEntityTypeConfiguration<Service>,
    IEntityTypeConfiguration<WorkingHour>,
    IEntityTypeConfiguration<TimeOff>,
    IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("Services");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Price).HasPrecision(18, 2);
    }

    public void Configure(EntityTypeBuilder<WorkingHour> builder)
    {
        builder.ToTable("WorkingHours");
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.WorkingHours)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<TimeOff> builder)
    {
        builder.ToTable("TimeOffs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reason).HasMaxLength(500);

        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.TimeOffs)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CancelReason).HasMaxLength(500);
        builder.Property(x => x.VerificationCode).HasMaxLength(20);
        builder.Property(x => x.DepositAmount).HasPrecision(18, 2);
        builder.Property(x => x.BloodSugar).HasPrecision(6, 1);
        builder.Property(x => x.TemperatureC).HasPrecision(4, 1);

        builder.HasIndex(x => new { x.DoctorId, x.StartAt })
            .IsUnique()
            .HasFilter("[Status] <> 5");

        builder.HasIndex(x => x.VerificationCode);

        builder.HasOne(x => x.Doctor)
            .WithMany(d => d.Appointments)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Patient)
            .WithMany(p => p.Appointments)
            .HasForeignKey(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Service)
            .WithMany(s => s.Appointments)
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.WaivedByUser)
            .WithMany()
            .HasForeignKey(x => x.WaivedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
