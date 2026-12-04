using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using VeterinaryClinic.Domain.Entities;

namespace VeterinaryClinic.Infrastructure.Data.Configurations
{
    public sealed class ClinicWorkingHoursConfiguration
    : IEntityTypeConfiguration<ClinicWorkingHours>
    {
        public void Configure(
            EntityTypeBuilder<ClinicWorkingHours> builder)
        {
            builder.ToTable("ClinicWorkingHours", table =>
            {
                table.HasCheckConstraint(
                    "CK_ClinicWorkingHours_ValidDay",
                    "[Day] BETWEEN 0 AND 6");
                table.HasCheckConstraint(
                    "CK_ClinicWorkingHours_ValidInterval",
                    "[StartTime] < [EndTime]");
            });
            builder.HasKey(hours => hours.Id);
            builder.Property(hours => hours.Id)
                .ValueGeneratedNever();
            builder.Property(hours => hours.Day)
                .HasConversion<int>()
                .IsRequired();
            builder.Property(hours => hours.StartTime)
                .HasColumnType("time")
                .IsRequired();
            builder.Property(hours => hours.EndTime)
                .HasColumnType("time")
                .IsRequired();
            builder.HasIndex(hours => new
            {
                hours.Day,
                hours.StartTime
            })
            .IsUnique()
            .HasFilter("[IsActive] = 1")
            .HasDatabaseName(
                "IX_ClinicWorkingHours_ActiveDayStart");
        }
    }
}
