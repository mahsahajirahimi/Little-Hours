using LittleHours.Domain.Enums.Focus;
using LittleHours.Domain.ValueObjects.Focus;

namespace LittleHours.Domain.Aggregates.Focus;

public sealed class FocusSession
{
    public Guid Id { get; }

    public string Activity { get; }

    public FocusDuration PlannedDuration { get; }

    public FocusSessionStatus Status { get; private set; }

    public DateTimeOffset StartedAt { get; }

    public DateTimeOffset? EndedAt { get; private set; }

    public DateTimeOffset LastTransitionAt { get; private set; }

    public TimeSpan AccumulatedFocusTime { get; private set; }

    private DateTimeOffset? _lastResumedAt;

    private FocusSession(
        string activity,
        FocusDuration plannedDuration,
        DateTimeOffset startedAt)
    {
        Id = Guid.NewGuid();
        Activity = activity;
        PlannedDuration = plannedDuration;
        StartedAt = startedAt;
        LastTransitionAt = startedAt;
        _lastResumedAt = startedAt;
        Status = FocusSessionStatus.Running;
    }

    private FocusSession(
        Guid id,
        string activity,
        FocusDuration plannedDuration,
        FocusSessionStatus status,
        DateTimeOffset startedAt,
        DateTimeOffset? endedAt,
        DateTimeOffset lastTransitionAt,
        TimeSpan accumulatedFocusTime)
    {
        Id = id;
        Activity = activity;
        PlannedDuration = plannedDuration;
        Status = status;
        StartedAt = startedAt;
        EndedAt = endedAt;
        LastTransitionAt = lastTransitionAt;
        AccumulatedFocusTime = accumulatedFocusTime;

        _lastResumedAt = status == FocusSessionStatus.Running
            ? lastTransitionAt
            : null;
    }

    public static FocusSession Start(
        string activity,
        FocusDuration plannedDuration,
        DateTimeOffset startedAt)
    {
        ArgumentNullException.ThrowIfNull(plannedDuration);

        return new FocusSession(
            NormalizeActivity(activity),
            plannedDuration,
            startedAt);
    }

    public static FocusSession Rehydrate(
        Guid id,
        string activity,
        FocusDuration plannedDuration,
        FocusSessionStatus status,
        DateTimeOffset startedAt,
        DateTimeOffset? endedAt,
        DateTimeOffset lastTransitionAt,
        TimeSpan accumulatedFocusTime)
    {
        ArgumentNullException.ThrowIfNull(plannedDuration);

        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                "Session ID cannot be empty.",
                nameof(id));
        }

        if (!Enum.IsDefined(typeof(FocusSessionStatus), status))
        {
            throw new ArgumentOutOfRangeException(
                nameof(status),
                "Invalid focus session status.");
        }

        var normalizedActivity = NormalizeActivity(activity);

        if (lastTransitionAt < startedAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(lastTransitionAt),
                "Last transition cannot precede session start.");
        }

        if (accumulatedFocusTime < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accumulatedFocusTime),
                "Accumulated focus time cannot be negative.");
        }

        if (accumulatedFocusTime > lastTransitionAt - startedAt)
        {
            throw new ArgumentException(
                "Accumulated focus time cannot exceed elapsed session time.",
                nameof(accumulatedFocusTime));
        }

        var isFinished = status is
            FocusSessionStatus.Completed or
            FocusSessionStatus.EndedEarly;

        if (isFinished != endedAt.HasValue)
        {
            throw new ArgumentException(
                "EndedAt must be set only for finished sessions.",
                nameof(endedAt));
        }

        if (endedAt.HasValue && endedAt.Value != lastTransitionAt)
        {
            throw new ArgumentException(
                "EndedAt must match the final transition timestamp.",
                nameof(endedAt));
        }

        if (status == FocusSessionStatus.Completed &&
            accumulatedFocusTime < plannedDuration.Value)
        {
            throw new ArgumentException(
                "Completed sessions must reach their planned duration.");
        }

        if (status == FocusSessionStatus.EndedEarly &&
            accumulatedFocusTime >= plannedDuration.Value)
        {
            throw new ArgumentException(
                "EndedEarly sessions must end before their planned duration.");
        }

        return new FocusSession(
            id,
            normalizedActivity,
            plannedDuration,
            status,
            startedAt,
            endedAt,
            lastTransitionAt,
            accumulatedFocusTime);
    }

    public TimeSpan GetFocusedTime(DateTimeOffset asOf)
    {
        EnsureValidTimestamp(asOf);

        if (Status != FocusSessionStatus.Running)
        {
            return AccumulatedFocusTime;
        }

        return AccumulatedFocusTime
            + (asOf - _lastResumedAt!.Value);
    }

    public TimeSpan GetRemainingTime(DateTimeOffset asOf)
    {
        var remaining = PlannedDuration.Value - GetFocusedTime(asOf);

        return remaining > TimeSpan.Zero
            ? remaining
            : TimeSpan.Zero;
    }

    public void Pause(DateTimeOffset occurredAt)
    {
        EnsureStatus(FocusSessionStatus.Running);

        AccumulatedFocusTime = GetFocusedTime(occurredAt);

        _lastResumedAt = null;
        LastTransitionAt = occurredAt;
        Status = FocusSessionStatus.Paused;
    }

    public void Resume(DateTimeOffset occurredAt)
    {
        EnsureStatus(FocusSessionStatus.Paused);
        EnsureValidTimestamp(occurredAt);

        _lastResumedAt = occurredAt;
        LastTransitionAt = occurredAt;
        Status = FocusSessionStatus.Running;
    }

    public void Complete(DateTimeOffset occurredAt)
    {
        EnsureActiveOrPaused();

        var focusedTime = GetFocusedTime(occurredAt);

        if (focusedTime < PlannedDuration.Value)
        {
            throw new InvalidOperationException(
                "The planned focus duration has not been reached.");
        }

        Finish(
            FocusSessionStatus.Completed,
            occurredAt,
            focusedTime);
    }

    public void EndEarly(DateTimeOffset occurredAt)
    {
        EnsureActiveOrPaused();

        var focusedTime = GetFocusedTime(occurredAt);

        if (focusedTime >= PlannedDuration.Value)
        {
            throw new InvalidOperationException(
                "The planned duration has been reached. Complete the session instead.");
        }

        Finish(
            FocusSessionStatus.EndedEarly,
            occurredAt,
            focusedTime);
    }

    private void Finish(
        FocusSessionStatus finalStatus,
        DateTimeOffset occurredAt,
        TimeSpan focusedTime)
    {
        AccumulatedFocusTime = focusedTime;
        _lastResumedAt = null;
        LastTransitionAt = occurredAt;
        EndedAt = occurredAt;
        Status = finalStatus;
    }

    private static string NormalizeActivity(string activity)
    {
        if (string.IsNullOrWhiteSpace(activity))
        {
            throw new ArgumentException(
                "Activity cannot be empty.",
                nameof(activity));
        }

        var normalized = activity.Trim();

        if (normalized.Length > 100)
        {
            throw new ArgumentException(
                "Activity cannot exceed 100 characters.",
                nameof(activity));
        }

        return normalized;
    }

    private void EnsureStatus(FocusSessionStatus expected)
    {
        if (Status != expected)
        {
            throw new InvalidOperationException(
                $"Expected session status {expected}, but found {Status}.");
        }
    }

    private void EnsureActiveOrPaused()
    {
        if (Status is not (
            FocusSessionStatus.Running or
            FocusSessionStatus.Paused))
        {
            throw new InvalidOperationException(
                "The session has already ended.");
        }
    }

    private void EnsureValidTimestamp(DateTimeOffset timestamp)
    {
        if (timestamp < LastTransitionAt)
        {
            throw new ArgumentOutOfRangeException(
                nameof(timestamp),
                "Timestamp cannot precede the last state transition.");
        }
    }
}