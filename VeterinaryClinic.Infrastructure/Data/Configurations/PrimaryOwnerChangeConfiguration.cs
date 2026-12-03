using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VeterinaryClinic.Domain.Entities;
using VeterinaryClinic.Infrastructure.Identity;

namespace VeterinaryClinic.Infrastructure.Data.Configurations;

public sealed class PrimaryOwnerChangeConfiguration
    : IEntityTypeConfiguration<PrimaryOwnerChange>
{
    public void Configure(
        EntityTypeBuilder<PrimaryOwnerChange> builder)
    {
        builder.ToTable("PrimaryOwnerChanges", table =>
        {
            table.HasCheckConstraint(
                "CK_PrimaryOwnerChanges_DifferentOwners",
                "[PreviousOwnerId] <> [NewOwnerId]");

            table.HasCheckConstraint(
                "CK_PrimaryOwnerChanges_ReasonNotEmpty",
                "LEN(LTRIM(RTRIM([Reason]))) > 0");
        });

        builder.HasKey(change => change.Id);

        builder.Property(change => change.Id)
            .ValueGeneratedNever();

        builder.Property(change => change.PreviousOwnerId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(change => change.NewOwnerId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(change => change.ChangedByUserId)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(change => change.Reason)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(change => change.ChangedAtUtc)
            .IsRequired();

        builder.HasOne<Animal>()
            .WithMany()
            .HasForeignKey(change => change.AnimalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(change => change.PreviousOwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(change => change.NewOwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(change => change.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(change => new
        {
            change.AnimalId,
            change.ChangedAtUtc
        })
        .HasDatabaseName(
            "IX_PrimaryOwnerChanges_AnimalDate");
    }
}