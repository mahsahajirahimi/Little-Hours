namespace LittleHours.Infrastructure.Persistence.Entities;

public sealed class FocusSessionRecord
{
    public Guid Id { get; set; }
    public string Activity { get; set; } = string.Empty;
    public int PlannedDurationMinutes { get; set; }
    public int Status { get; set; }
    public long StartedAtUtcTicks { get; set; }
    public long? EndedAtUtcTicks { get; set; }
    public long LastTransitionAtUtcTicks { get; set; }
    public long AccumulatedFocusTimeTicks { get; set; }
}
