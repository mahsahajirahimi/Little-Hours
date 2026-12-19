using LittleHours.Application.Contracts.Focus;

namespace LittleHours.Infrastructure.SystemIntegration;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
