using System;
using System.Threading;
using System.Threading.Tasks;
using LittleHours.Application.Contracts.Focus;
using LittleHours.Application.Contracts.Rewards;
using LittleHours.Application.UseCases.Focus;
using LittleHours.Application.UseCases.Rewards;
using LittleHours.Domain.Aggregates.Rewards;
using LittleHours.Domain.Enums.Focus;
using LittleHours.Infrastructure.Persistence;
using LittleHours.Infrastructure.Persistence.Repositories;
using LittleHours.Infrastructure.Persistence.Transactions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LittleHours.Infrastructure.Tests.Persistence;

public sealed class FocusRewardsIntegrationTests
{
    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; }
            = new DateTimeOffset(
                2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

        public void AdvanceMinutes(int minutes)
        {
            UtcNow = UtcNow.AddMinutes(minutes);
        }
    }

    private sealed class FailingRewardRepository
        : IRewardWalletRepository
    {
        private readonly IRewardWalletRepository _inner;

        public FailingRewardRepository(
            IRewardWalletRepository inner)
        {
            _inner = inner;
        }

        public Task<RewardWallet?> GetAsync(
            CancellationToken cancellationToken = default)
        {
            return _inner.GetAsync(cancellationToken);
        }

        public async Task SaveAsync(
            RewardWallet wallet,
            CancellationToken cancellationToken = default)
        {
            await _inner.SaveAsync(wallet, cancellationToken);

            throw new InvalidOperationException(
                "Simulated reward persistence failure.");
        }
    }

    private static DbContextOptions<FocusDbContext> CreateOptions(
        SqliteConnection connection)
    {
        return new DbContextOptionsBuilder<FocusDbContext>()
            .UseSqlite(connection)
            .Options;
    }

    private static FocusSessionManagementUseCase CreateUseCase(
        FocusDbContext context,
        TestClock clock,
        IRewardWalletRepository? rewards = null)
    {
        return new FocusSessionManagementUseCase(
            new FocusSessionRepository(context),
            clock,
            new EfFocusCompletionTransaction(context),
            new GrantFocusRewardUseCase(
                rewards ?? new RewardWalletRepository(context)));
    }

    [Fact]
    public async Task CompleteAsync_ShouldPersistSessionAndReward()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = CreateOptions(connection);
        var clock = new TestClock();
        Guid sessionId;

        await using (var context = new FocusDbContext(options))
        {
            await context.Database.MigrateAsync();

            var useCase = CreateUseCase(context, clock);

            var session = await useCase.StartAsync("Study", 25);
            sessionId = session.Id;

            clock.AdvanceMinutes(25);

            var completed = await useCase.CompleteAsync(sessionId);

            Assert.Equal(
                FocusSessionStatus.Completed,
                completed.Status);
        }

        await using (var context = new FocusDbContext(options))
        {
            var focus = new FocusSessionRepository(context);
            var rewards = new RewardWalletRepository(context);

            var session = await focus.GetByIdAsync(sessionId);
            var wallet = await rewards.GetAsync();

            Assert.NotNull(session);
            Assert.Equal(
                FocusSessionStatus.Completed,
                session!.Status);

            Assert.NotNull(wallet);
            Assert.Equal(25, wallet!.Balance);
            Assert.Single(wallet.Credits);
        }
    }

    [Fact]
    public async Task CompleteAsync_ShouldExcludePausedTime()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        await using var context =
            new FocusDbContext(CreateOptions(connection));

        await context.Database.MigrateAsync();

        var clock = new TestClock();
        var useCase = CreateUseCase(context, clock);

        var session = await useCase.StartAsync("Study", 25);

        clock.AdvanceMinutes(10);
        await useCase.PauseAsync(session.Id);

        clock.AdvanceMinutes(30);
        await useCase.ResumeAsync(session.Id);

        clock.AdvanceMinutes(15);
        await useCase.CompleteAsync(session.Id);

        var wallet = await new RewardWalletRepository(context)
            .GetAsync();

        Assert.NotNull(wallet);
        Assert.Equal(25, wallet!.Balance);
    }

    [Fact]
    public async Task EndEarlyAsync_ShouldNotGrantReward()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        await using var context =
            new FocusDbContext(CreateOptions(connection));

        await context.Database.MigrateAsync();

        var clock = new TestClock();
        var useCase = CreateUseCase(context, clock);

        var session = await useCase.StartAsync("Study", 25);

        clock.AdvanceMinutes(10);

        var ended = await useCase.EndEarlyAsync(session.Id);

        var wallet = await new RewardWalletRepository(context)
            .GetAsync();

        Assert.Equal(FocusSessionStatus.EndedEarly, ended.Status);
        Assert.Null(wallet);
    }

    [Fact]
    public async Task CompleteAsync_ShouldNotGrantDuplicateReward()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        await using var context =
            new FocusDbContext(CreateOptions(connection));

        await context.Database.MigrateAsync();

        var clock = new TestClock();
        var useCase = CreateUseCase(context, clock);

        var session = await useCase.StartAsync("Study", 25);

        clock.AdvanceMinutes(25);

        await useCase.CompleteAsync(session.Id);
        await useCase.CompleteAsync(session.Id);

        var wallet = await new RewardWalletRepository(context)
            .GetAsync();

        Assert.NotNull(wallet);
        Assert.Equal(25, wallet!.Balance);
        Assert.Single(wallet.Credits);
    }

    [Fact]
    public async Task CompleteAsync_ShouldRollbackBothWritesOnFailure()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = CreateOptions(connection);
        var clock = new TestClock();
        Guid sessionId;

        await using (var context = new FocusDbContext(options))
        {
            await context.Database.MigrateAsync();

            var rewards = new RewardWalletRepository(context);

            var existingWallet = RewardWallet.Create();
            existingWallet.GrantFocusReward(Guid.NewGuid(), 10);
            await rewards.SaveAsync(existingWallet);

            var useCase = CreateUseCase(
                context,
                clock,
                new FailingRewardRepository(rewards));

            var session = await useCase.StartAsync("Study", 25);
            sessionId = session.Id;

            clock.AdvanceMinutes(25);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => useCase.CompleteAsync(sessionId));

            var persistedSession =
                await new FocusSessionRepository(context)
                    .GetByIdAsync(sessionId);

            var persistedWallet = await rewards.GetAsync();

            Assert.NotNull(persistedSession);
            Assert.Equal(
                FocusSessionStatus.Running,
                persistedSession!.Status);

            Assert.NotNull(persistedWallet);
            Assert.Equal(10, persistedWallet!.Balance);
            Assert.Single(persistedWallet.Credits);

            var retryUseCase = CreateUseCase(context, clock);
            await retryUseCase.CompleteAsync(sessionId);
        }

        await using (var context = new FocusDbContext(options))
        {
            var session = await new FocusSessionRepository(context)
                .GetByIdAsync(sessionId);

            var wallet = await new RewardWalletRepository(context)
                .GetAsync();

            Assert.NotNull(session);
            Assert.Equal(
                FocusSessionStatus.Completed,
                session!.Status);

            Assert.NotNull(wallet);
            Assert.Equal(35, wallet!.Balance);
            Assert.Equal(2, wallet.Credits.Count);
        }
    }
}
