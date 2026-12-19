using LittleHours.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LittleHours.Infrastructure.Persistence.Configurations;

public sealed class FocusSessionRecordConfiguration
    : IEntityTypeConfiguration<FocusSessionRecord>
{
    public void Configure(EntityTypeBuilder<FocusSessionRecord> builder)
    {
        builder.ToTable("focus_sessions", table =>
        {
            table.HasCheckConstraint(
                "CK_focus_sessions_duration",
                "\"PlannedDurationMinutes\" BETWEEN 1 AND 240");

            table.HasCheckConstraint(
                "CK_focus_sessions_accumulated_time",
                "\"AccumulatedFocusTimeTicks\" >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Activity)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.PlannedDurationMinutes).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.StartedAtUtcTicks).IsRequired();
        builder.Property(x => x.LastTransitionAtUtcTicks).IsRequired();
        builder.Property(x => x.AccumulatedFocusTimeTicks).IsRequired();

        builder.HasIndex(x => x.LastTransitionAtUtcTicks);
    }
}
