using LittleHours.Domain.Aggregates.Focus;
using LittleHours.Domain.Enums.Focus;
using LittleHours.Domain.ValueObjects.Focus;
using LittleHours.Infrastructure.Persistence;
using LittleHours.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tests.Persistence;

public sealed class FocusSessionRepositoryTests
{
    private static readonly DateTimeOffset StartTime =
        new(2026, 12, 19, 9, 0, 0, TimeSpan.Zero);

    private static async Task<SqliteConnection> CreateConnectionAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        await using var context = new FocusDbContext(
            CreateOptions(connection));

        await context.Database.EnsureCreatedAsync();

        return connection;
    }

    private static DbContextOptions<FocusDbContext> CreateOptions(
        SqliteConnection connection)
    {
        return new DbContextOptionsBuilder<FocusDbContext>()
            .UseSqlite(connection)
            .Options;
    }

    [Fact]
    public async Task AddAndGet_RunningSession_PreservesCurrentFocusSegment()
    {
        await using var connection = await CreateConnectionAsync();
        var options = CreateOptions(connection);

        var session = FocusSession.Start(
            "Study",
            FocusDuration.FromMinutes(25),
            StartTime);

        session.Pause(StartTime.AddMinutes(5));
        session.Resume(StartTime.AddMinutes(10));

        await using (var context = new FocusDbContext(options))
        {
            await new FocusSessionRepository(context).AddAsync(session);
        }

        await using (var context = new FocusDbContext(options))
        {
            var restored = await new FocusSessionRepository(context)
                .GetByIdAsync(session.Id);

            Assert.NotNull(restored);
            Assert.Equal(FocusSessionStatus.Running, restored.Status);
            Assert.Equal(
                TimeSpan.FromMinutes(10),
                restored.GetFocusedTime(StartTime.AddMinutes(15)));
        }
    }

    [Fact]
    public async Task AddAndGet_PausedSession_DoesNotAccumulateTime()
    {
        await using var connection = await CreateConnectionAsync();
        var options = CreateOptions(connection);

        var session = FocusSession.Start(
            "Reading",
            FocusDuration.FromMinutes(25),
            StartTime);

        session.Pause(StartTime.AddMinutes(10));

        await using (var context = new FocusDbContext(options))
        {
            await new FocusSessionRepository(context).AddAsync(session);
        }

        await using (var context = new FocusDbContext(options))
        {
            var restored = await new FocusSessionRepository(context)
                .GetByIdAsync(session.Id);

            Assert.NotNull(restored);
            Assert.Equal(FocusSessionStatus.Paused, restored.Status);
            Assert.Equal(
                TimeSpan.FromMinutes(10),
                restored.GetFocusedTime(StartTime.AddMinutes(30)));
        }
    }

    [Fact]
    public async Task SaveAsync_PersistsSessionStateChanges()
    {
        await using var connection = await CreateConnectionAsync();
        var options = CreateOptions(connection);

        var session = FocusSession.Start(
            "Programming",
            FocusDuration.FromMinutes(25),
            StartTime);

        await using (var context = new FocusDbContext(options))
        {
            await new FocusSessionRepository(context).AddAsync(session);
        }

        session.Pause(StartTime.AddMinutes(12));

        await using (var context = new FocusDbContext(options))
        {
            await new FocusSessionRepository(context).SaveAsync(session);
        }

        await using (var context = new FocusDbContext(options))
        {
            var restored = await new FocusSessionRepository(context)
                .GetByIdAsync(session.Id);

            Assert.NotNull(restored);
            Assert.Equal(FocusSessionStatus.Paused, restored.Status);
            Assert.Equal(
                TimeSpan.FromMinutes(12),
                restored.AccumulatedFocusTime);
        }
    }

    [Fact]
    public async Task AddAndGet_CompletedSession_PreservesFinalState()
    {
        await using var connection = await CreateConnectionAsync();
        var options = CreateOptions(connection);

        var session = FocusSession.Start(
            "Work",
            FocusDuration.FromMinutes(25),
            StartTime);

        session.Complete(StartTime.AddMinutes(25));

        await using (var context = new FocusDbContext(options))
        {
            await new FocusSessionRepository(context).AddAsync(session);
        }

        await using (var context = new FocusDbContext(options))
        {
            var restored = await new FocusSessionRepository(context)
                .GetByIdAsync(session.Id);

            Assert.NotNull(restored);
            Assert.Equal(FocusSessionStatus.Completed, restored.Status);
            Assert.Equal(StartTime.AddMinutes(25), restored.EndedAt);
            Assert.Equal(
                TimeSpan.FromMinutes(25),
                restored.AccumulatedFocusTime);
        }
    }

    [Fact]
    public async Task SaveAsync_ThrowsWhenSessionDoesNotExist()
    {
        await using var connection = await CreateConnectionAsync();
        var options = CreateOptions(connection);

        var session = FocusSession.Start(
            "Study",
            FocusDuration.FromMinutes(25),
            StartTime);

        await using var context = new FocusDbContext(options);

        var repository = new FocusSessionRepository(context);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => repository.SaveAsync(session));
    }

    [Fact]
    public async Task GetLatestActiveAsync_ReturnsLatestUnfinishedSession()
    {
        await using var connection = await CreateConnectionAsync();
        var options = CreateOptions(connection);

        var paused = FocusSession.Start(
            "Reading",
            FocusDuration.FromMinutes(25),
            StartTime);

        paused.Pause(StartTime.AddMinutes(5));

        var running = FocusSession.Start(
            "Programming",
            FocusDuration.FromMinutes(25),
            StartTime.AddMinutes(10));

        var completed = FocusSession.Start(
            "Finished work",
            FocusDuration.FromMinutes(25),
            StartTime);

        completed.Complete(StartTime.AddMinutes(25));

        await using var context = new FocusDbContext(options);

        var repository = new FocusSessionRepository(context);

        await repository.AddAsync(paused);
        await repository.AddAsync(completed);
        await repository.AddAsync(running);

        var latest = await repository.GetLatestActiveAsync();

        Assert.NotNull(latest);
        Assert.Equal(running.Id, latest.Id);
        Assert.Equal(FocusSessionStatus.Running, latest.Status);
    }
}
