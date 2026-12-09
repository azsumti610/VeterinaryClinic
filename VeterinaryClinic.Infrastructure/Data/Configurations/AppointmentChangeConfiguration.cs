using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure.Data.Configurations;

public sealed class AppointmentChangeConfiguration
    : IEntityTypeConfiguration<AppointmentChange>
{
    public void Configure(
        EntityTypeBuilder<AppointmentChange> builder)
    {
        builder.ToTable("AppointmentChanges", table =>
        {
            table.HasCheckConstraint(
                "CK_AppointmentChanges_ValidType",
                "[Type] BETWEEN 0 AND 8");

            table.HasCheckConstraint(
                "CK_AppointmentChanges_ValidNewStatus",
                "[NewStatus] BETWEEN 0 AND 7");

            table.HasCheckConstraint(
                "CK_AppointmentChanges_ValidPreviousStatus",
                "[PreviousStatus] IS NULL OR " +
                "[PreviousStatus] BETWEEN 0 AND 7");

            table.HasCheckConstraint(
                "CK_AppointmentChanges_ReasonNotEmpty",
                "LEN(LTRIM(RTRIM([Reason]))) > 0");

            table.HasCheckConstraint(
                "CK_AppointmentChanges_ValidNewInterval",
                "[NewStartsAtUtc] < [NewEndsAtUtc] AND " +
                "[NewEndsAtUtc] <= [NewOccupiedUntilUtc]");

            table.HasCheckConstraint(
                "CK_AppointmentChanges_ValidPreviousInterval",
                "[PreviousStartsAtUtc] IS NULL OR " +
                "([PreviousStartsAtUtc] < [PreviousEndsAtUtc] AND " +
                "[PreviousEndsAtUtc] <= [PreviousOccupiedUntilUtc])");

            table.HasCheckConstraint(
                "CK_AppointmentChanges_PreviousState",
                "([Type] = 0 AND " +
                "[PreviousStatus] IS NULL AND " +
                "[PreviousDoctorId] IS NULL AND " +
                "[PreviousStartsAtUtc] IS NULL AND " +
                "[PreviousEndsAtUtc] IS NULL AND " +
                "[PreviousOccupiedUntilUtc] IS NULL) OR " +
                "([Type] <> 0 AND " +
                "[PreviousStatus] IS NOT NULL AND " +
                "[PreviousDoctorId] IS NOT NULL AND " +
                "[PreviousStartsAtUtc] IS NOT NULL AND " +
                "[PreviousEndsAtUtc] IS NOT NULL AND " +
                "[PreviousOccupiedUntilUtc] IS NOT NULL)");
        });

        builder.HasKey(change => change.Id);

        builder.Property(change => change.Id)
            .ValueGeneratedNever();

        builder.Property(change => change.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(change => change.PreviousStatus)
            .HasConversion<int>();

        builder.Property(change => change.NewStatus)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(change => change.ChangedByUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(change => change.PreviousDoctorId)
            .HasMaxLength(450);

        builder.Property(change => change.NewDoctorId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(change => change.Reason)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(change => change.ChangedAtUtc)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Property(change => change.PreviousStartsAtUtc)
            .HasColumnType("datetimeoffset");

        builder.Property(change => change.PreviousEndsAtUtc)
            .HasColumnType("datetimeoffset");

        builder.Property(change => change.PreviousOccupiedUntilUtc)
            .HasColumnType("datetimeoffset");

        builder.Property(change => change.NewStartsAtUtc)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Property(change => change.NewEndsAtUtc)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Property(change => change.NewOccupiedUntilUtc)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.HasOne<Appointment>()
            .WithMany()
            .HasForeignKey(change => change.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(change => change.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(change => change.PreviousDoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(change => change.NewDoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(change => new
        {
            change.AppointmentId,
            change.ChangedAtUtc
        })
        .HasDatabaseName("IX_AppointmentChanges_AppointmentDate");
    }
}