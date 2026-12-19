using LittleHours.Application.Contracts.Focus;
using LittleHours.Domain.Aggregates.Focus;
using LittleHours.Domain.Enums.Focus;
using LittleHours.Domain.ValueObjects.Focus;
using LittleHours.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace LittleHours.Infrastructure.Persistence.Repositories;

public sealed class FocusSessionRepository : IFocusSessionRepository
{
    private readonly FocusDbContext _dbContext;

    public FocusSessionRepository(FocusDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<FocusSession?> GetLatestActiveAsync(
        CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.FocusSessions
            .AsNoTracking()
            .Where(x =>
                x.Status == (int)FocusSessionStatus.Running ||
                x.Status == (int)FocusSessionStatus.Paused)
            .OrderByDescending(x => x.LastTransitionAtUtcTicks)
            .FirstOrDefaultAsync(cancellationToken);

        return record is null ? null : ToDomain(record);
    }

    public async Task<FocusSession?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.FocusSessions
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        return record is null ? null : ToDomain(record);
    }

    public async Task AddAsync(
        FocusSession session,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        await _dbContext.FocusSessions.AddAsync(
            ToRecord(session),
            cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveAsync(
        FocusSession session,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        var record = await _dbContext.FocusSessions
            .SingleOrDefaultAsync(
                x => x.Id == session.Id,
                cancellationToken);

        if (record is null)
        {
            throw new KeyNotFoundException(
                $"Focus session '{session.Id}' was not found.");
        }

        UpdateRecord(record, session);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static FocusSessionRecord ToRecord(FocusSession session)
    {
        return new FocusSessionRecord
        {
            Id = session.Id,
            Activity = session.Activity,
            PlannedDurationMinutes =
                checked((int)session.PlannedDuration.Value.TotalMinutes),
            Status = (int)session.Status,
            StartedAtUtcTicks = session.StartedAt.UtcDateTime.Ticks,
            EndedAtUtcTicks = session.EndedAt?.UtcDateTime.Ticks,
            LastTransitionAtUtcTicks =
                session.LastTransitionAt.UtcDateTime.Ticks,
            AccumulatedFocusTimeTicks =
                session.AccumulatedFocusTime.Ticks
        };
    }

    private static void UpdateRecord(
        FocusSessionRecord record,
        FocusSession session)
    {
        record.Activity = session.Activity;
        record.PlannedDurationMinutes =
            checked((int)session.PlannedDuration.Value.TotalMinutes);
        record.Status = (int)session.Status;
        record.StartedAtUtcTicks = session.StartedAt.UtcDateTime.Ticks;
        record.EndedAtUtcTicks = session.EndedAt?.UtcDateTime.Ticks;
        record.LastTransitionAtUtcTicks =
            session.LastTransitionAt.UtcDateTime.Ticks;
        record.AccumulatedFocusTimeTicks =
            session.AccumulatedFocusTime.Ticks;
    }

    private static FocusSession ToDomain(FocusSessionRecord record)
    {
        return FocusSession.Rehydrate(
            record.Id,
            record.Activity,
            FocusDuration.FromMinutes(record.PlannedDurationMinutes),
            (FocusSessionStatus)record.Status,
            FromUtcTicks(record.StartedAtUtcTicks),
            record.EndedAtUtcTicks.HasValue
                ? FromUtcTicks(record.EndedAtUtcTicks.Value)
                : null,
            FromUtcTicks(record.LastTransitionAtUtcTicks),
            TimeSpan.FromTicks(record.AccumulatedFocusTimeTicks));
    }

    private static DateTimeOffset FromUtcTicks(long ticks)
    {
        return new DateTimeOffset(ticks, TimeSpan.Zero);
    }
}
