using MediCare.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Infrastructure.Persistence.Configurations;

public class WhatsAppAndSystemConfiguration :
    IEntityTypeConfiguration<WhatsAppConversation>,
    IEntityTypeConfiguration<WhatsAppMessage>,
    IEntityTypeConfiguration<ClinicSettings>,
    IEntityTypeConfiguration<AuditLog>,
    IEntityTypeConfiguration<ChatMessage>,
    IEntityTypeConfiguration<ChatReadState>
{
    public void Configure(EntityTypeBuilder<WhatsAppConversation> builder)
    {
        builder.ToTable("WhatsAppConversations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.Phone).IsUnique();
    }

    public void Configure(EntityTypeBuilder<WhatsAppMessage> builder)
    {
        builder.ToTable("WhatsAppMessages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.WaMessageId).HasMaxLength(150).IsRequired();
        builder.Property(x => x.MediaUrl).HasMaxLength(1000);
        builder.HasIndex(x => x.WaMessageId).IsUnique();

        builder.HasOne(x => x.Conversation)
            .WithMany(c => c.Messages)
            .HasForeignKey(x => x.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.RelatedAppointment)
            .WithMany(a => a.WhatsAppMessages)
            .HasForeignKey(x => x.RelatedAppointmentId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<ClinicSettings> builder)
    {
        builder.ToTable("ClinicSettings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ClinicName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Address).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        builder.Property(x => x.WhatsAppPhoneNumberId).HasMaxLength(100);
        builder.Property(x => x.DepositPercent).HasPrecision(5, 2);
        builder.Property(x => x.CashInstructions).HasMaxLength(500);
        builder.Property(x => x.VodafoneCashInstructions).HasMaxLength(500);
        builder.Property(x => x.InstaPayInstructions).HasMaxLength(500);
        builder.Property(x => x.BankTransferInstructions).HasMaxLength(500);
        builder.Property(x => x.PublicSlug).HasMaxLength(150).IsRequired();
        builder.Property(x => x.SeoTitle).HasMaxLength(200);
        builder.HasIndex(x => x.PublicSlug).IsUnique();
    }

    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Action).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Entity).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityId).HasMaxLength(100).IsRequired();

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.ToTable("ChatMessages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SenderUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.Body).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => x.SentAt);

        builder.HasOne(x => x.SenderUser)
            .WithMany()
            .HasForeignKey(x => x.SenderUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ChatReadState> builder)
    {
        builder.ToTable("ChatReadStates");
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.UserId).HasMaxLength(450).IsRequired();

        builder.HasOne(x => x.User)
            .WithOne()
            .HasForeignKey<ChatReadState>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
