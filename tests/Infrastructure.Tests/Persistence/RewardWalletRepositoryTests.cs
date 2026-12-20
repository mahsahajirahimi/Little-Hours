using System;
using System.Threading.Tasks;
using LittleHours.Domain.Aggregates.Rewards;
using LittleHours.Infrastructure.Persistence;
using LittleHours.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LittleHours.Infrastructure.Tests.Persistence;

public sealed class RewardWalletRepositoryTests
{
    private static DbContextOptions<FocusDbContext> CreateOptions(
        SqliteConnection connection)
    {
        return new DbContextOptionsBuilder<FocusDbContext>()
            .UseSqlite(connection)
            .Options;
    }

    [Fact]
    public async Task GetAsync_ShouldReturnNullWhenWalletDoesNotExist()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        await using var context =
            new FocusDbContext(CreateOptions(connection));

        await context.Database.MigrateAsync();

        var repository = new RewardWalletRepository(context);

        var wallet = await repository.GetAsync();

        Assert.Null(wallet);
    }

    [Fact]
    public async Task SaveAsync_ShouldPersistWalletAndCredits()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = CreateOptions(connection);
        var sessionId = Guid.NewGuid();

        await using (var context = new FocusDbContext(options))
        {
            await context.Database.MigrateAsync();

            var repository = new RewardWalletRepository(context);
            var wallet = RewardWallet.Create();

            wallet.GrantFocusReward(sessionId, 25);

            await repository.SaveAsync(wallet);
        }

        await using (var context = new FocusDbContext(options))
        {
            var repository = new RewardWalletRepository(context);

            var wallet = await repository.GetAsync();

            Assert.NotNull(wallet);
            Assert.Equal(25, wallet!.Balance);

            var credit = Assert.Single(wallet.Credits);

            Assert.Equal(sessionId, credit.FocusSessionId);
            Assert.Equal(25, credit.Coins);
        }
    }

    [Fact]
    public async Task SaveAsync_ShouldPersistAdditionalRewards()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = CreateOptions(connection);

        await using (var context = new FocusDbContext(options))
        {
            await context.Database.MigrateAsync();

            var repository = new RewardWalletRepository(context);

            var wallet = RewardWallet.Create();
            wallet.GrantFocusReward(Guid.NewGuid(), 25);

            await repository.SaveAsync(wallet);
        }

        await using (var context = new FocusDbContext(options))
        {
            var repository = new RewardWalletRepository(context);

            var wallet = await repository.GetAsync();

            Assert.NotNull(wallet);

            wallet!.GrantFocusReward(Guid.NewGuid(), 15);

            await repository.SaveAsync(wallet);
        }

        await using (var context = new FocusDbContext(options))
        {
            var repository = new RewardWalletRepository(context);

            var wallet = await repository.GetAsync();

            Assert.NotNull(wallet);
            Assert.Equal(40, wallet!.Balance);
            Assert.Equal(2, wallet.Credits.Count);
        }
    }

    [Fact]
    public async Task GetAsync_ShouldRestoreRewardIdempotency()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = CreateOptions(connection);
        var sessionId = Guid.NewGuid();

        await using (var context = new FocusDbContext(options))
        {
            await context.Database.MigrateAsync();

            var repository = new RewardWalletRepository(context);

            var wallet = RewardWallet.Create();
            wallet.GrantFocusReward(sessionId, 25);

            await repository.SaveAsync(wallet);
        }

        await using (var context = new FocusDbContext(options))
        {
            var repository = new RewardWalletRepository(context);

            var wallet = await repository.GetAsync();

            Assert.NotNull(wallet);

            var granted = wallet!.GrantFocusReward(sessionId, 25);

            Assert.False(granted);
            Assert.Equal(25, wallet.Balance);
            Assert.Single(wallet.Credits);
        }
    }

    [Fact]
    public async Task SaveAsync_ShouldRejectMultipleWallets()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = CreateOptions(connection);

        await using (var context = new FocusDbContext(options))
        {
            await context.Database.MigrateAsync();

            var repository = new RewardWalletRepository(context);

            await repository.SaveAsync(RewardWallet.Create());
        }

        await using (var context = new FocusDbContext(options))
        {
            var repository = new RewardWalletRepository(context);

            await Assert.ThrowsAsync<DbUpdateException>(
                () => repository.SaveAsync(RewardWallet.Create()));
        }

        await using (var context = new FocusDbContext(options))
        {
            Assert.Equal(
                1,
                await context.RewardWallets.CountAsync());
        }
    }

    [Fact]
    public async Task SaveAsync_ShouldRejectConcurrentBalanceUpdate()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = CreateOptions(connection);

        await using (var context = new FocusDbContext(options))
        {
            await context.Database.MigrateAsync();

            var repository = new RewardWalletRepository(context);

            var wallet = RewardWallet.Create();
            wallet.GrantFocusReward(Guid.NewGuid(), 10);

            await repository.SaveAsync(wallet);
        }

        await using (var firstContext = new FocusDbContext(options))
        await using (var secondContext = new FocusDbContext(options))
        {
            var firstRepository =
                new RewardWalletRepository(firstContext);

            var secondRepository =
                new RewardWalletRepository(secondContext);

            var firstWallet = await firstRepository.GetAsync();
            var secondWallet = await secondRepository.GetAsync();

            Assert.NotNull(firstWallet);
            Assert.NotNull(secondWallet);

            firstWallet!.GrantFocusReward(Guid.NewGuid(), 5);
            secondWallet!.GrantFocusReward(Guid.NewGuid(), 7);

            await firstRepository.SaveAsync(firstWallet);

            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
                () => secondRepository.SaveAsync(secondWallet));
        }

        await using (var context = new FocusDbContext(options))
        {
            var repository = new RewardWalletRepository(context);

            var wallet = await repository.GetAsync();

            Assert.NotNull(wallet);
            Assert.Equal(15, wallet!.Balance);
            Assert.Equal(2, wallet.Credits.Count);
        }
    }
}
