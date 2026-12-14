using LittleHours.Domain.Enums.Focus;

namespace LittleHours.Application.DTOs.Focus;

public sealed record FocusSessionDto(
    Guid Id,
    string Activity,
    FocusSessionStatus Status,
    TimeSpan PlannedDuration,
    TimeSpan FocusedTime,
    TimeSpan RemainingTime,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt
);