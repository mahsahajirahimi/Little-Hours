using System.Threading;
using System.Threading.Tasks;
using LittleHours.Application.Contracts.Rewards;
using LittleHours.Domain.Aggregates.Rewards;

namespace LittleHours.Application.Tests.Rewards;

internal sealed class FakeRewardWalletRepository
    : IRewardWalletRepository
{
    public RewardWallet? Wallet { get; private set; }

    public int SaveCount { get; private set; }

    public Task<RewardWallet?> GetAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Wallet);
    }

    public Task SaveAsync(
        RewardWallet wallet,
        CancellationToken cancellationToken = default)
    {
        Wallet = wallet;
        SaveCount++;

        return Task.CompletedTask;
    }
}
