using System;
using System.Threading.Tasks;
using LittleHours.Application.UseCases.Rewards;
using LittleHours.Domain.Enums.Focus;
using Xunit;

namespace LittleHours.Application.Tests.Rewards;

public sealed class GetRewardBalanceUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_ShouldReturnZeroWithoutWallet()
    {
        var repository = new FakeRewardWalletRepository();
        var useCase = new GetRewardBalanceUseCase(repository);

        var balance = await useCase.ExecuteAsync();

        Assert.Equal(0, balance);
        Assert.Equal(0, repository.SaveCount);
        Assert.Null(repository.Wallet);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldReturnCurrentBalance()
    {
        var repository = new FakeRewardWalletRepository();

        var grantUseCase = new GrantFocusRewardUseCase(repository);
        var balanceUseCase = new GetRewardBalanceUseCase(repository);

        await grantUseCase.ExecuteAsync(
            Guid.NewGuid(),
            FocusSessionStatus.Completed,
            TimeSpan.FromMinutes(25));

        var balance = await balanceUseCase.ExecuteAsync();

        Assert.Equal(25, balance);
        Assert.Equal(1, repository.SaveCount);
    }
}
