using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure.Data.Configurations;

public sealed class AppointmentConfiguration
    : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments", table =>
        {
            table.HasCheckConstraint(
                "CK_Appointments_ValidStatus",
                "[Status] BETWEEN 0 AND 7");

            table.HasCheckConstraint(
                "CK_Appointments_ValidServiceType",
                "[ServiceTypeSnapshot] IN (0, 1)");

            table.HasCheckConstraint(
                "CK_Appointments_NameNotEmpty",
                "LEN(LTRIM(RTRIM([ServiceNameSnapshot]))) > 0");

            table.HasCheckConstraint(
                "CK_Appointments_ValidDuration",
                "[DurationMinutesSnapshot] BETWEEN 1 AND 1440");

            table.HasCheckConstraint(
                "CK_Appointments_ValidBuffer",
                "[BufferMinutesSnapshot] >= 0 AND " +
                "CAST([DurationMinutesSnapshot] AS bigint) + " +
                "CAST([BufferMinutesSnapshot] AS bigint) <= 1440");

            table.HasCheckConstraint(
                "CK_Appointments_ValidDates",
                "[CreatedAtUtc] < [StartsAtUtc] AND " +
                "[LastChangedAtUtc] >= [CreatedAtUtc]");

            table.HasCheckConstraint(
                "CK_Appointments_EndMatchesDuration",
                "[EndsAtUtc] = DATEADD(minute, " +
                "[DurationMinutesSnapshot], [StartsAtUtc])");

            table.HasCheckConstraint(
                "CK_Appointments_OccupiedUntilMatchesBuffer",
                "[OccupiedUntilUtc] = DATEADD(minute, " +
                "[BufferMinutesSnapshot], [EndsAtUtc])");
        });

        builder.HasKey(appointment => appointment.Id);

        builder.Property(appointment => appointment.Id)
            .ValueGeneratedNever();

        builder.Property(appointment => appointment.DoctorId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(appointment => appointment.BookedByUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(appointment => appointment.ServiceNameSnapshot)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(appointment => appointment.ServiceTypeSnapshot)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(appointment => appointment.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(appointment => appointment.StartsAtUtc)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Property(appointment => appointment.EndsAtUtc)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Property(appointment => appointment.OccupiedUntilUtc)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Property(appointment => appointment.CreatedAtUtc)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Property(appointment => appointment.LastChangedAtUtc)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Ignore(appointment => appointment.RequiresApproval);

        builder.Property<byte[]>("RowVersion")
            .IsRowVersion()
            .IsRequired();

        builder.HasOne<Animal>()
            .WithMany()
            .HasForeignKey(appointment => appointment.AnimalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ClinicService>()
            .WithMany()
            .HasForeignKey(appointment => appointment.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(appointment => appointment.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(appointment => appointment.BookedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(appointment => new
        {
            appointment.DoctorId,
            appointment.StartsAtUtc
        })
        .IsUnique()
        .HasFilter("[Status] <> 2 AND [Status] <> 3")
        .HasDatabaseName("IX_Appointments_DoctorStart");

        builder.HasIndex(appointment => new
        {
            appointment.AnimalId,
            appointment.StartsAtUtc
        })
        .IsUnique()
        .HasFilter("[Status] <> 2 AND [Status] <> 3")
        .HasDatabaseName("IX_Appointments_AnimalStart");
    }
}