namespace LittleHours.Application.Contracts.Focus;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
