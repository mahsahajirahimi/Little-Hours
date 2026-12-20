using System;
using System.Collections.Generic;
using System.Linq;

namespace LittleHours.Domain.Aggregates.Rewards;

public sealed class RewardWallet
{
    private readonly List<FocusRewardCredit> _credits = new();

    public Guid Id { get; private set; }

    public int Balance { get; private set; }

    public IReadOnlyList<FocusRewardCredit> Credits
        => _credits.AsReadOnly();

    private RewardWallet()
    {
    }

    public static RewardWallet Create()
    {
        return new RewardWallet
        {
            Id = Guid.NewGuid(),
            Balance = 0
        };
    }

    public bool GrantFocusReward(Guid focusSessionId, int coins)
    {
        if (focusSessionId == Guid.Empty)
        {
            throw new ArgumentException(
                "Focus session ID cannot be empty.",
                nameof(focusSessionId));
        }

        if (coins <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(coins));
        }

        if (_credits.Any(x => x.FocusSessionId == focusSessionId))
        {
            return false;
        }

        var newBalance = checked(Balance + coins);

        var credit = new FocusRewardCredit(
            focusSessionId,
            coins);

        _credits.Add(credit);
        Balance = newBalance;

        return true;
    }
}
