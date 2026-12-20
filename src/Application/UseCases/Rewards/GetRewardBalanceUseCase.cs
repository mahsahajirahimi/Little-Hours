using System.Threading;
using System.Threading.Tasks;
using LittleHours.Application.Contracts.Rewards;

namespace LittleHours.Application.UseCases.Rewards;

public sealed class GetRewardBalanceUseCase
{
    private readonly IRewardWalletRepository _repository;

    public GetRewardBalanceUseCase(IRewardWalletRepository repository)
    {
        _repository = repository;
    }

    public async Task<int> ExecuteAsync(
        CancellationToken cancellationToken = default)
    {
        var wallet = await _repository.GetAsync(cancellationToken);

        return wallet?.Balance ?? 0;
    }
}
