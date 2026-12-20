using System;
using System.Threading.Tasks;
using LittleHours.Application.UseCases.Rewards;
using LittleHours.Domain.Enums.Focus;
using Xunit;

namespace LittleHours.Application.Tests.Rewards;

public sealed class GrantFocusRewardUseCaseTests
{
    private readonly FakeRewardWalletRepository _repository = new();

    [Fact]
    public async Task ExecuteAsync_ShouldRewardCompletedSession()
    {
        var useCase = new GrantFocusRewardUseCase(_repository);

        var result = await useCase.ExecuteAsync(
            Guid.NewGuid(),
            FocusSessionStatus.Completed,
            TimeSpan.FromMinutes(25));

        Assert.True(result.Granted);
        Assert.Equal(25, result.CoinsGranted);
        Assert.Equal(25, result.Balance);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldRewardOnlyFullMinutes()
    {
        var useCase = new GrantFocusRewardUseCase(_repository);

        var result = await useCase.ExecuteAsync(
            Guid.NewGuid(),
            FocusSessionStatus.Completed,
            TimeSpan.FromSeconds(150));

        Assert.True(result.Granted);
        Assert.Equal(2, result.CoinsGranted);
        Assert.Equal(2, result.Balance);
    }

    [Theory]
    [InlineData(FocusSessionStatus.Running)]
    [InlineData(FocusSessionStatus.Paused)]
    public async Task ExecuteAsync_ShouldNotRewardIncompleteSession(
        FocusSessionStatus status)
    {
        var useCase = new GrantFocusRewardUseCase(_repository);

        var result = await useCase.ExecuteAsync(
            Guid.NewGuid(),
            status,
            TimeSpan.FromMinutes(25));

        Assert.False(result.Granted);
        Assert.Equal(0, result.CoinsGranted);
        Assert.Equal(0, result.Balance);
        Assert.Equal(0, _repository.SaveCount);
        Assert.Null(_repository.Wallet);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldNotRewardLessThanOneMinute()
    {
        var useCase = new GrantFocusRewardUseCase(_repository);

        var result = await useCase.ExecuteAsync(
            Guid.NewGuid(),
            FocusSessionStatus.Completed,
            TimeSpan.FromSeconds(59));

        Assert.False(result.Granted);
        Assert.Equal(0, result.CoinsGranted);
        Assert.Equal(0, _repository.SaveCount);
        Assert.Null(_repository.Wallet);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldAccumulateRewards()
    {
        var useCase = new GrantFocusRewardUseCase(_repository);

        await useCase.ExecuteAsync(
            Guid.NewGuid(),
            FocusSessionStatus.Completed,
            TimeSpan.FromMinutes(25));

        var result = await useCase.ExecuteAsync(
            Guid.NewGuid(),
            FocusSessionStatus.Completed,
            TimeSpan.FromMinutes(15));

        Assert.True(result.Granted);
        Assert.Equal(15, result.CoinsGranted);
        Assert.Equal(40, result.Balance);
        Assert.Equal(2, _repository.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldNotRewardSessionTwice()
    {
        var useCase = new GrantFocusRewardUseCase(_repository);
        var sessionId = Guid.NewGuid();

        await useCase.ExecuteAsync(
            sessionId,
            FocusSessionStatus.Completed,
            TimeSpan.FromMinutes(25));

        var result = await useCase.ExecuteAsync(
            sessionId,
            FocusSessionStatus.Completed,
            TimeSpan.FromMinutes(25));

        Assert.False(result.Granted);
        Assert.Equal(0, result.CoinsGranted);
        Assert.Equal(25, result.Balance);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldRejectNegativeDuration()
    {
        var useCase = new GrantFocusRewardUseCase(_repository);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => useCase.ExecuteAsync(
                Guid.NewGuid(),
                FocusSessionStatus.Completed,
                TimeSpan.FromMinutes(-1)));

        Assert.Equal(0, _repository.SaveCount);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldRejectEmptySessionId()
    {
        var useCase = new GrantFocusRewardUseCase(_repository);

        await Assert.ThrowsAsync<ArgumentException>(
            () => useCase.ExecuteAsync(
                Guid.Empty,
                FocusSessionStatus.Completed,
                TimeSpan.FromMinutes(25)));

        Assert.Equal(0, _repository.SaveCount);
    }
}
