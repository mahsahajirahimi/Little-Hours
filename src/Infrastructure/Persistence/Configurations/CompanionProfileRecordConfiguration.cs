using LittleHours.Domain.ValueObjects.Companion;
using LittleHours.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LittleHours.Infrastructure.Persistence.Configurations;

public sealed class CompanionProfileRecordConfiguration
    : IEntityTypeConfiguration<CompanionProfileRecord>
{
    public void Configure(
        EntityTypeBuilder<CompanionProfileRecord> builder)
    {
        builder.ToTable("CompanionProfiles", table =>
        {
            table.HasCheckConstraint(
                "CK_CompanionProfiles_Slot",
                "\"Slot\" = 1");

            table.HasCheckConstraint(
                "CK_CompanionProfiles_Name",
                $"length(\"Name\") BETWEEN 1 AND {CompanionName.MaxLength}");
        });

        builder.HasKey(x => x.Slot);

        builder.Property(x => x.Slot)
            .ValueGeneratedNever();

        builder.Property(x => x.Id)
            .IsRequired();

        builder.HasIndex(x => x.Id)
            .IsUnique();

        builder.Property(x => x.Name)
            .HasMaxLength(CompanionName.MaxLength)
            .IsRequired();
    }
}
