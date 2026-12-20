using System.Threading;
using System.Threading.Tasks;
using LittleHours.Domain.Aggregates.Rewards;

namespace LittleHours.Application.Contracts.Rewards;

public interface IRewardWalletRepository
{
    Task<RewardWallet?> GetAsync(
        CancellationToken cancellationToken = default);

    Task SaveAsync(
        RewardWallet wallet,
        CancellationToken cancellationToken = default);
}
