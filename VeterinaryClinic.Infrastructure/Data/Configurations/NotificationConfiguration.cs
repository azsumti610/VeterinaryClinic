using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure.Data.Configurations;

public sealed class NotificationConfiguration
    : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications", table =>
        {
            table.HasCheckConstraint(
                "CK_Notifications_TitleNotEmpty",
                "LEN(LTRIM(RTRIM([Title]))) > 0");

            table.HasCheckConstraint(
                "CK_Notifications_MessageNotEmpty",
                "LEN(LTRIM(RTRIM([Message]))) > 0");

            table.HasCheckConstraint(
                "CK_Notifications_ValidRead",
                "([IsRead] = 0 AND [ReadAtUtc] IS NULL) OR " +
                "([IsRead] = 1 AND [ReadAtUtc] IS NOT NULL)");
        });

        builder.HasKey(notification => notification.Id);

        builder.Property(notification => notification.Id)
            .ValueGeneratedNever();

        builder.Property(notification => notification.UserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(notification => notification.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(notification => notification.Message)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(notification => notification.CreatedAtUtc)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Property(notification => notification.ReadAtUtc)
            .HasColumnType("datetimeoffset");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(notification => notification.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Appointment>()
            .WithMany()
            .HasForeignKey(notification => notification.RelatedAppointmentId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(notification => new
        {
            notification.UserId,
            notification.IsRead,
            notification.CreatedAtUtc
        })
        .HasDatabaseName("IX_Notifications_UserReadCreated");
    }
}