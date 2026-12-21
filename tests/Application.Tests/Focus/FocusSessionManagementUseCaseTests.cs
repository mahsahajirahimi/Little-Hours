using LittleHours.Application.Contracts.Focus;
using LittleHours.Application.UseCases.Focus;
using LittleHours.Domain.Aggregates.Focus;
using LittleHours.Domain.Enums.Focus;

namespace Application.Tests.Focus;

public sealed class FocusSessionManagementUseCaseTests
{
    private static readonly DateTimeOffset StartTime =
        new(2026, 12, 14, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task StartAsync_CreatesAndPersistsSession()
    {
        var (useCase, _, repository) = CreateSut();

        var result = await useCase.StartAsync("Study", 25);

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Study", result.Activity);
        Assert.Equal(FocusSessionStatus.Running, result.Status);
        Assert.Equal(TimeSpan.FromMinutes(25), result.PlannedDuration);
        Assert.Equal(TimeSpan.Zero, result.FocusedTime);
        Assert.Equal(TimeSpan.FromMinutes(25), result.RemainingTime);
        Assert.Equal(1, repository.AddCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(241)]
    public async Task StartAsync_RejectsInvalidDuration(int minutes)
    {
        var (useCase, _, repository) = CreateSut();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => useCase.StartAsync("Study", minutes));

        Assert.Equal(0, repository.AddCount);
    }

    [Fact]
    public async Task StartAsync_RejectsEmptyActivity()
    {
        var (useCase, _, repository) = CreateSut();

        await Assert.ThrowsAsync<ArgumentException>(
            () => useCase.StartAsync(" ", 25));

        Assert.Equal(0, repository.AddCount);
    }

    [Fact]
    public async Task GetAsync_ReturnsNullForUnknownSession()
    {
        var (useCase, _, _) = CreateSut();

        var result = await useCase.GetAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_CalculatesCurrentFocusTime()
    {
        var (useCase, clock, _) = CreateSut();

        var started = await useCase.StartAsync("Coding", 25);

        clock.UtcNow = StartTime.AddMinutes(8);

        var result = await useCase.GetAsync(started.Id);

        Assert.NotNull(result);
        Assert.Equal(TimeSpan.FromMinutes(8), result.FocusedTime);
        Assert.Equal(TimeSpan.FromMinutes(17), result.RemainingTime);
    }

    [Fact]
    public async Task PauseAndResume_ExcludePausedTime()
    {
        var (useCase, clock, repository) = CreateSut();

        var started = await useCase.StartAsync("Reading", 25);

        clock.UtcNow = StartTime.AddMinutes(10);
        var paused = await useCase.PauseAsync(started.Id);

        Assert.Equal(FocusSessionStatus.Paused, paused.Status);

        clock.UtcNow = StartTime.AddMinutes(20);

        var whilePaused = await useCase.GetAsync(started.Id);

        Assert.NotNull(whilePaused);
        Assert.Equal(
            TimeSpan.FromMinutes(10),
            whilePaused.FocusedTime);

        var resumed = await useCase.ResumeAsync(started.Id);

        Assert.Equal(FocusSessionStatus.Running, resumed.Status);

        clock.UtcNow = StartTime.AddMinutes(25);

        var result = await useCase.GetAsync(started.Id);

        Assert.NotNull(result);
        Assert.Equal(TimeSpan.FromMinutes(15), result.FocusedTime);
        Assert.Equal(TimeSpan.FromMinutes(10), result.RemainingTime);
        Assert.Equal(2, repository.SaveCount);
    }

    [Fact]
    public async Task CompleteAsync_RejectsUnfinishedSession()
    {
        var (useCase, clock, repository) = CreateSut();

        var started = await useCase.StartAsync("Study", 25);

        clock.UtcNow = StartTime.AddMinutes(20);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => useCase.CompleteAsync(started.Id));

        var result = await useCase.GetAsync(started.Id);

        Assert.NotNull(result);
        Assert.Equal(FocusSessionStatus.Running, result.Status);
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public async Task CompleteAsync_PersistsCompletedSession()
    {
        var (useCase, clock, repository) = CreateSut();

        var started = await useCase.StartAsync("Coding", 25);

        clock.UtcNow = StartTime.AddMinutes(25);

        var completed = await useCase.CompleteAsync(started.Id);

        Assert.Equal(FocusSessionStatus.Completed, completed.Status);
        Assert.Equal(TimeSpan.FromMinutes(25), completed.FocusedTime);
        Assert.Equal(TimeSpan.Zero, completed.RemainingTime);
        Assert.Equal(clock.UtcNow, completed.EndedAt);
        Assert.Equal(1, repository.SaveCount);

        clock.UtcNow = StartTime.AddMinutes(40);

        var result = await useCase.GetAsync(started.Id);

        Assert.NotNull(result);
        Assert.Equal(TimeSpan.FromMinutes(25), result.FocusedTime);
    }

    [Fact]
    public async Task CompleteAsync_AcceptsPausedSessionAtTarget()
    {
        var (useCase, clock, _) = CreateSut();

        var started = await useCase.StartAsync("Study", 25);

        clock.UtcNow = StartTime.AddMinutes(25);
        await useCase.PauseAsync(started.Id);

        clock.UtcNow = StartTime.AddMinutes(35);
        var result = await useCase.CompleteAsync(started.Id);

        Assert.Equal(FocusSessionStatus.Completed, result.Status);
        Assert.Equal(TimeSpan.FromMinutes(25), result.FocusedTime);
    }

    [Fact]
    public async Task EndEarlyAsync_PreservesActualFocusTime()
    {
        var (useCase, clock, repository) = CreateSut();

        var started = await useCase.StartAsync("Writing", 25);

        clock.UtcNow = StartTime.AddMinutes(12);

        var result = await useCase.EndEarlyAsync(started.Id);

        Assert.Equal(FocusSessionStatus.EndedEarly, result.Status);
        Assert.Equal(TimeSpan.FromMinutes(12), result.FocusedTime);
        Assert.Equal(clock.UtcNow, result.EndedAt);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task PauseAsync_ThrowsForUnknownSession()
    {
        var (useCase, _, repository) = CreateSut();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => useCase.PauseAsync(Guid.NewGuid()));

        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public async Task ResumeAsync_RequiresPausedSession()
    {
        var (useCase, clock, repository) = CreateSut();

        var started = await useCase.StartAsync("Study", 25);

        clock.UtcNow = StartTime.AddMinutes(5);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => useCase.ResumeAsync(started.Id));

        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public async Task RecoverActiveSessionAsync_PausesRunningSessionWithoutCountingUnpersistedTime()
    {
        var (useCase, clock, repository) = CreateSut();

        var started = await useCase.StartAsync("Study", 25);

        clock.UtcNow = StartTime.AddMinutes(10);

        var recovered = await useCase.RecoverActiveSessionAsync();

        Assert.NotNull(recovered);
        Assert.Equal(started.Id, recovered.Id);
        Assert.Equal(
            LittleHours.Domain.Enums.Focus.FocusSessionStatus.Paused,
            recovered.Status);
        Assert.Equal(TimeSpan.Zero, recovered.FocusedTime);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task RecoverActiveSessionAsync_PreservesAlreadyPausedSession()
    {
        var (useCase, clock, repository) = CreateSut();

        var started = await useCase.StartAsync("Study", 25);

        clock.UtcNow = StartTime.AddMinutes(5);

        await useCase.PauseAsync(started.Id);

        var saveCountBeforeRecovery = repository.SaveCount;

        clock.UtcNow = StartTime.AddHours(1);

        var recovered = await useCase.RecoverActiveSessionAsync();

        Assert.NotNull(recovered);
        Assert.Equal(
            LittleHours.Domain.Enums.Focus.FocusSessionStatus.Paused,
            recovered.Status);
        Assert.Equal(TimeSpan.FromMinutes(5), recovered.FocusedTime);
        Assert.Equal(saveCountBeforeRecovery, repository.SaveCount);
    }

    [Fact]
    public async Task PauseActiveSessionAsync_SavesFocusTimeAtShutdown()
    {
        var (useCase, clock, repository) = CreateSut();

        await useCase.StartAsync("Study", 25);

        clock.UtcNow = StartTime.AddMinutes(8);

        var paused = await useCase.PauseActiveSessionAsync();

        Assert.NotNull(paused);
        Assert.Equal(
            LittleHours.Domain.Enums.Focus.FocusSessionStatus.Paused,
            paused.Status);
        Assert.Equal(TimeSpan.FromMinutes(8), paused.FocusedTime);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task RecoverActiveSessionAsync_ReturnsNullWhenNoActiveSessionExists()
    {
        var (useCase, _, repository) = CreateSut();

        var recovered = await useCase.RecoverActiveSessionAsync();

        Assert.Null(recovered);
        Assert.Equal(0, repository.SaveCount);
    }

    private static (
        FocusSessionManagementUseCase UseCase,
        FakeClock Clock,
        InMemoryFocusSessionRepository Repository) CreateSut()
    {
        var clock = new FakeClock
        {
            UtcNow = StartTime
        };

        var repository = new InMemoryFocusSessionRepository();

        var useCase = new FocusSessionManagementUseCase(
            repository,
            clock,
            new LittleHours.Application.Tests.Focus.FakeFocusCompletionTransaction(),
            new LittleHours.Application.UseCases.Rewards.GrantFocusRewardUseCase(
                new LittleHours.Application.Tests.Rewards.FakeRewardWalletRepository()));

        return (useCase, clock, repository);
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; }
    }

    private sealed class InMemoryFocusSessionRepository
        : IFocusSessionRepository
    {
        private readonly Dictionary<Guid, FocusSession> _sessions = new();

        public int AddCount { get; private set; }

        public int SaveCount { get; private set; }

        public Task<FocusSession?> GetLatestActiveAsync(
            CancellationToken cancellationToken = default)
        {
            var session = _sessions.Values
                .Where(x =>
                    x.Status == LittleHours.Domain.Enums.Focus.FocusSessionStatus.Running ||
                    x.Status == LittleHours.Domain.Enums.Focus.FocusSessionStatus.Paused)
                .OrderByDescending(x => x.LastTransitionAt)
                .FirstOrDefault();

            return Task.FromResult(session);
        }

        public Task<FocusSession?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            _sessions.TryGetValue(id, out var session);

            return Task.FromResult(session);
        }

        public Task AddAsync(
            FocusSession session,
            CancellationToken cancellationToken = default)
        {
            _sessions.Add(session.Id, session);
            AddCount++;

            return Task.CompletedTask;
        }

        public Task SaveAsync(
            FocusSession session,
            CancellationToken cancellationToken = default)
        {
            if (!_sessions.ContainsKey(session.Id))
            {
                throw new InvalidOperationException(
                    "Cannot save an unknown session.");
            }

            _sessions[session.Id] = session;
            SaveCount++;

            return Task.CompletedTask;
        }
    }
}
