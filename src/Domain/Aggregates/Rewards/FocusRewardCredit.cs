using System;

namespace LittleHours.Domain.Aggregates.Rewards;

public sealed class FocusRewardCredit
{
    public Guid FocusSessionId { get; private set; }

    public int Coins { get; private set; }

    private FocusRewardCredit()
    {
    }

    internal FocusRewardCredit(Guid focusSessionId, int coins)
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

        FocusSessionId = focusSessionId;
        Coins = coins;
    }
}
