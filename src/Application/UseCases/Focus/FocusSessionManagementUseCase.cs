using LittleHours.Application.Contracts.Focus;
using LittleHours.Application.DTOs.Focus;
using LittleHours.Application.UseCases.Rewards;
using LittleHours.Domain.Aggregates.Focus;
using LittleHours.Domain.Enums.Focus;
using LittleHours.Domain.ValueObjects.Focus;

namespace LittleHours.Application.UseCases.Focus;

public sealed class FocusSessionManagementUseCase
{
    private readonly IFocusSessionRepository _repository;
    private readonly IClock _clock;
    private readonly IFocusCompletionTransaction _completionTransaction;
    private readonly GrantFocusRewardUseCase _grantFocusReward;

    public FocusSessionManagementUseCase(
        IFocusSessionRepository repository,
        IClock clock,
        IFocusCompletionTransaction completionTransaction,
        GrantFocusRewardUseCase grantFocusReward)
    {
        _repository = repository;
        _clock = clock;
        _completionTransaction = completionTransaction;
        _grantFocusReward = grantFocusReward;
    }

    public async Task<FocusSessionDto> StartAsync(
        string activity,
        int durationMinutes,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;

        var duration = FocusDuration.FromMinutes(durationMinutes);

        var session = FocusSession.Start(
            activity,
            duration,
            now);

        await _repository.AddAsync(session, cancellationToken);

        return ToDto(session, now);
    }

    public async Task<FocusSessionDto?> GetAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var session = await _repository.GetByIdAsync(
            sessionId,
            cancellationToken);

        return session is null
            ? null
            : ToDto(session, _clock.UtcNow);
    }

    public async Task<FocusSessionDto?> RecoverActiveSessionAsync(
        CancellationToken cancellationToken = default)
    {
        var session = await _repository.GetLatestActiveAsync(
            cancellationToken);

        if (session is null)
        {
            return null;
        }

        if (session.Status == FocusSessionStatus.Running)
        {
            // Do not count the time between the last persisted transition
            // and application recovery.
            session.Pause(session.LastTransitionAt);

            await _repository.SaveAsync(
                session,
                cancellationToken);
        }

        return ToDto(session, _clock.UtcNow);
    }

    public async Task<FocusSessionDto?> PauseActiveSessionAsync(
        CancellationToken cancellationToken = default)
    {
        var session = await _repository.GetLatestActiveAsync(
            cancellationToken);

        if (session is null)
        {
            return null;
        }

        var now = _clock.UtcNow;

        if (session.Status == FocusSessionStatus.Running)
        {
            session.Pause(now);

            await _repository.SaveAsync(
                session,
                cancellationToken);
        }

        return ToDto(session, now);
    }

    public async Task<FocusSessionDto> PauseAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var session = await LoadRequiredAsync(sessionId, cancellationToken);
        var now = _clock.UtcNow;

        session.Pause(now);

        await _repository.SaveAsync(session, cancellationToken);

        return ToDto(session, now);
    }

    public async Task<FocusSessionDto> ResumeAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var session = await LoadRequiredAsync(sessionId, cancellationToken);
        var now = _clock.UtcNow;

        session.Resume(now);

        await _repository.SaveAsync(session, cancellationToken);

        return ToDto(session, now);
    }

    public Task<FocusSessionDto> CompleteAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        return _completionTransaction.ExecuteAsync(
            async token =>
            {
                var session = await LoadRequiredAsync(sessionId, token);
                var now = _clock.UtcNow;

                if (session.Status == FocusSessionStatus.Completed)
                {
                    return ToDto(session, now);
                }

                session.Complete(now);

                await _repository.SaveAsync(session, token);

                await _grantFocusReward.ExecuteAsync(
                    session.Id,
                    session.Status,
                    session.AccumulatedFocusTime,
                    token);

                return ToDto(session, now);
            },
            cancellationToken);
    }

    public async Task<FocusSessionDto> EndEarlyAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default)
    {
        var session = await LoadRequiredAsync(sessionId, cancellationToken);
        var now = _clock.UtcNow;

        session.EndEarly(now);

        await _repository.SaveAsync(session, cancellationToken);

        return ToDto(session, now);
    }

    private async Task<FocusSession> LoadRequiredAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var session = await _repository.GetByIdAsync(
            sessionId,
            cancellationToken);

        return session ?? throw new KeyNotFoundException(
            $"Focus session '{sessionId}' was not found.");
    }

    private static FocusSessionDto ToDto(
        FocusSession session,
        DateTimeOffset now)
    {
        return new FocusSessionDto(
            session.Id,
            session.Activity,
            session.Status,
            session.PlannedDuration.Value,
            session.GetFocusedTime(now),
            session.GetRemainingTime(now),
            session.StartedAt,
            session.EndedAt);
    }
}
