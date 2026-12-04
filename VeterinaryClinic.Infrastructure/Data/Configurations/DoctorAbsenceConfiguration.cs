using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure.Data.Configurations
{
    public sealed class DoctorAbsenceConfiguration
    : IEntityTypeConfiguration<DoctorAbsence>
    {
        public void Configure(
            EntityTypeBuilder<DoctorAbsence> builder)
        {
            builder.ToTable("DoctorAbsences", table =>
            {
                table.HasCheckConstraint(
                    "CK_DoctorAbsences_ValidInterval",
                    "[StartsAtUtc] < [EndsAtUtc]");
                table.HasCheckConstraint(
                    "CK_DoctorAbsences_ReasonNotEmpty",
                    "LEN(LTRIM(RTRIM([Reason]))) > 0");
            });
            builder.HasKey(absence => absence.Id);
            builder.Property(absence => absence.Id)
                .ValueGeneratedNever();
            builder.Property(absence => absence.DoctorId)
                .HasMaxLength(450)
                .IsRequired();
            builder.Property(absence => absence.StartsAtUtc)
                .HasColumnType("datetimeoffset")
                .IsRequired();
            builder.Property(absence => absence.EndsAtUtc)
                .HasColumnType("datetimeoffset")
                .IsRequired();
            builder.Property(absence => absence.Reason)
                .HasMaxLength(1000)
                .IsRequired();
            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(absence => absence.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(absence => new
            {
                absence.DoctorId,
                absence.StartsAtUtc
            })
            .HasDatabaseName(
                "IX_DoctorAbsences_DoctorStart");
        }
    }
}
