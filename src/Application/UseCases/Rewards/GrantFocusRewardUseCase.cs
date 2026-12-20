using System;
using System.Threading;
using System.Threading.Tasks;
using LittleHours.Application.Contracts.Rewards;
using LittleHours.Application.DTOs.Rewards;
using LittleHours.Domain.Aggregates.Rewards;
using LittleHours.Domain.Enums.Focus;

namespace LittleHours.Application.UseCases.Rewards;

public sealed class GrantFocusRewardUseCase
{
    private readonly IRewardWalletRepository _repository;

    public GrantFocusRewardUseCase(IRewardWalletRepository repository)
    {
        _repository = repository;
    }

    public async Task<RewardGrantResultDto> ExecuteAsync(
        Guid focusSessionId,
        FocusSessionStatus status,
        TimeSpan focusedDuration,
        CancellationToken cancellationToken = default)
    {
        if (focusSessionId == Guid.Empty)
        {
            throw new ArgumentException(
                "Focus session ID cannot be empty.",
                nameof(focusSessionId));
        }

        if (focusedDuration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(focusedDuration));
        }

        var wallet = await _repository.GetAsync(cancellationToken);

        if (status != FocusSessionStatus.Completed)
        {
            return new RewardGrantResultDto(
                false,
                0,
                wallet?.Balance ?? 0);
        }

        var coins = checked(
            (int)(focusedDuration.Ticks / TimeSpan.TicksPerMinute));

        if (coins == 0)
        {
            return new RewardGrantResultDto(
                false,
                0,
                wallet?.Balance ?? 0);
        }

        wallet ??= RewardWallet.Create();

        var granted = wallet.GrantFocusReward(
            focusSessionId,
            coins);

        if (!granted)
        {
            return new RewardGrantResultDto(
                false,
                0,
                wallet.Balance);
        }

        await _repository.SaveAsync(wallet, cancellationToken);

        return new RewardGrantResultDto(
            true,
            coins,
            wallet.Balance);
    }
}
