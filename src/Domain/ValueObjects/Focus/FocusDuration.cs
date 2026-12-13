namespace LittleHours.Domain.ValueObjects.Focus;

public sealed record FocusDuration
{
    public TimeSpan Value { get; }

    private FocusDuration(TimeSpan value)
    {
        Value = value;
    }

    public static FocusDuration FromMinutes(int minutes)
    {
        if (minutes is < 1 or > 240)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minutes),
                "Focus duration must be between 1 and 240 minutes.");
        }

        return new FocusDuration(TimeSpan.FromMinutes(minutes));
    }
}
