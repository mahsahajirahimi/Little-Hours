using System;
using LittleHours.Domain.Aggregates.Rewards;
using Xunit;

namespace LittleHours.Domain.Tests.Rewards;

public sealed class RewardWalletTests
{
    [Fact]
    public void Create_ShouldCreateEmptyWallet()
    {
        var wallet = RewardWallet.Create();

        Assert.NotEqual(Guid.Empty, wallet.Id);
        Assert.Equal(0, wallet.Balance);
        Assert.Empty(wallet.Credits);
    }

    [Fact]
    public void GrantFocusReward_ShouldIncreaseBalance()
    {
        var wallet = RewardWallet.Create();

        var granted = wallet.GrantFocusReward(Guid.NewGuid(), 25);

        Assert.True(granted);
        Assert.Equal(25, wallet.Balance);
        Assert.Single(wallet.Credits);
    }

    [Fact]
    public void GrantFocusReward_ShouldStoreSessionIdAndCoins()
    {
        var wallet = RewardWallet.Create();
        var sessionId = Guid.NewGuid();

        wallet.GrantFocusReward(sessionId, 25);

        var credit = Assert.Single(wallet.Credits);

        Assert.Equal(sessionId, credit.FocusSessionId);
        Assert.Equal(25, credit.Coins);
    }

    [Fact]
    public void GrantFocusReward_ShouldAccumulateRewards()
    {
        var wallet = RewardWallet.Create();

        wallet.GrantFocusReward(Guid.NewGuid(), 25);
        wallet.GrantFocusReward(Guid.NewGuid(), 15);

        Assert.Equal(40, wallet.Balance);
        Assert.Equal(2, wallet.Credits.Count);
    }

    [Fact]
    public void GrantFocusReward_ShouldNotRewardSameSessionTwice()
    {
        var wallet = RewardWallet.Create();
        var sessionId = Guid.NewGuid();

        var first = wallet.GrantFocusReward(sessionId, 25);
        var second = wallet.GrantFocusReward(sessionId, 25);

        Assert.True(first);
        Assert.False(second);
        Assert.Equal(25, wallet.Balance);
        Assert.Single(wallet.Credits);
    }

    [Fact]
    public void GrantFocusReward_ShouldIgnoreDuplicateWithDifferentAmount()
    {
        var wallet = RewardWallet.Create();
        var sessionId = Guid.NewGuid();

        wallet.GrantFocusReward(sessionId, 25);

        var granted = wallet.GrantFocusReward(sessionId, 50);

        Assert.False(granted);
        Assert.Equal(25, wallet.Balance);
        Assert.Single(wallet.Credits);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-25)]
    public void GrantFocusReward_ShouldRejectInvalidCoins(int coins)
    {
        var wallet = RewardWallet.Create();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => wallet.GrantFocusReward(Guid.NewGuid(), coins));

        Assert.Equal(0, wallet.Balance);
        Assert.Empty(wallet.Credits);
    }

    [Fact]
    public void GrantFocusReward_ShouldRejectEmptySessionId()
    {
        var wallet = RewardWallet.Create();

        Assert.Throws<ArgumentException>(
            () => wallet.GrantFocusReward(Guid.Empty, 25));

        Assert.Equal(0, wallet.Balance);
        Assert.Empty(wallet.Credits);
    }

    [Fact]
    public void GrantFocusReward_ShouldPreventBalanceOverflow()
    {
        var wallet = RewardWallet.Create();

        wallet.GrantFocusReward(Guid.NewGuid(), int.MaxValue);

        Assert.Throws<OverflowException>(
            () => wallet.GrantFocusReward(Guid.NewGuid(), 1));

        Assert.Equal(int.MaxValue, wallet.Balance);
        Assert.Single(wallet.Credits);
    }
}
