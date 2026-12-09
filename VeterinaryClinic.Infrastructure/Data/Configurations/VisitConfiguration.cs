using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure.Data.Configurations;

public sealed class VisitConfiguration
    : IEntityTypeConfiguration<Visit>
{
    public void Configure(EntityTypeBuilder<Visit> builder)
    {
        builder.ToTable("Visits", table =>
        {
            table.HasCheckConstraint(
                "CK_Visits_ValidType",
                "[Type] IN (0, 1)");

            table.HasCheckConstraint(
                "CK_Visits_ValidStatus",
                "[Status] IN (0, 1)");

            table.HasCheckConstraint(
                "CK_Visits_AppointmentMatchesType",
                "([Type] = 0 AND [AppointmentId] IS NOT NULL) OR " +
                "([Type] = 1 AND [AppointmentId] IS NULL)");

            table.HasCheckConstraint(
                "CK_Visits_ChiefComplaintNotEmpty",
                "LEN(LTRIM(RTRIM([ChiefComplaint]))) > 0");

            table.HasCheckConstraint(
                "CK_Visits_ValidCompletion",
                "([Status] = 0 AND [CompletedAtUtc] IS NULL) OR " +
                "([Status] = 1 AND [CompletedAtUtc] IS NOT NULL AND " +
                "[CompletedAtUtc] >= [StartedAtUtc])");

            table.HasCheckConstraint(
                "CK_Visits_ValidDelay",
                "[ArrivalDelayMinutes] IS NULL OR [ArrivalDelayMinutes] >= 0");
        });

        builder.HasKey(visit => visit.Id);

        builder.Property(visit => visit.Id)
            .ValueGeneratedNever();

        builder.Property(visit => visit.DoctorId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(visit => visit.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(visit => visit.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(visit => visit.StartedAtUtc)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Property(visit => visit.CompletedAtUtc)
            .HasColumnType("datetimeoffset");

        builder.Property(visit => visit.ChiefComplaint)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(visit => visit.SummaryNotes)
            .HasMaxLength(2000);

        builder.HasOne<Animal>()
            .WithMany()
            .HasForeignKey(visit => visit.AnimalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(visit => visit.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Appointment>()
            .WithMany()
            .HasForeignKey(visit => visit.AppointmentId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(visit => visit.AppointmentId)
            .IsUnique()
            .HasFilter("[AppointmentId] IS NOT NULL")
            .HasDatabaseName("IX_Visits_AppointmentId");

        builder.HasIndex(visit => new
        {
            visit.AnimalId,
            visit.StartedAtUtc
        })
        .HasDatabaseName("IX_Visits_AnimalStarted");
    }
}