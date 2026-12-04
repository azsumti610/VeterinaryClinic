using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure.Data.Configurations
{
    public sealed class WorkingHoursExceptionConfiguration
    : IEntityTypeConfiguration<WorkingHoursException>
    {
        public void Configure(
            EntityTypeBuilder<WorkingHoursException> builder)
        {
            builder.ToTable("WorkingHoursExceptions", table =>
            {
                table.HasCheckConstraint(
                    "CK_WorkingHoursExceptions_ReasonNotEmpty",
                    "LEN(LTRIM(RTRIM([Reason]))) > 0");
                table.HasCheckConstraint(
                    "CK_WorkingHoursExceptions_ValidHours",
                    "([IsClosed] = 1 AND " +
                    "[StartTime] IS NULL AND [EndTime] IS NULL) OR " +
                    "([IsClosed] = 0 AND " +
                    "[StartTime] IS NOT NULL AND " +
                    "[EndTime] IS NOT NULL AND " +
                    "[StartTime] < [EndTime])");
            });
            builder.HasKey(exception => exception.Id);
            builder.Property(exception => exception.Id)
                .ValueGeneratedNever();
            builder.Property(exception => exception.DoctorId)
                .HasMaxLength(450)
                .IsRequired(false);
            builder.Property(exception => exception.Date)
                .HasColumnType("date")
                .IsRequired();
            builder.Property(exception => exception.StartTime)
                .HasColumnType("time");
            builder.Property(exception => exception.EndTime)
                .HasColumnType("time");
            builder.Property(exception => exception.Reason)
                .HasMaxLength(1000)
                .IsRequired();
            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(exception => exception.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasIndex(exception => new
            {
                exception.Date,
                exception.DoctorId
            })
            .IsUnique()
            .HasFilter("[IsActive] = 1 AND [IsClosed] = 1")
            .HasDatabaseName(
                "IX_WorkingHoursExceptions_ActiveClosedDay");
            builder.HasIndex(exception => new
            {
                exception.Date,
                exception.DoctorId,
                exception.StartTime
            })
            .IsUnique()
            .HasFilter("[IsActive] = 1 AND [IsClosed] = 0")
            .HasDatabaseName(
                "IX_WorkingHoursExceptions_ActiveOpenStart");
        }
    }

}
