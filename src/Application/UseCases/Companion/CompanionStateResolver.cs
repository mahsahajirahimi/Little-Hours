using System;
using LittleHours.Domain.Enums.Companion;
using LittleHours.Domain.Enums.Focus;

namespace LittleHours.Application.UseCases.Companion;

public static class CompanionStateResolver
{
    public static CompanionState Resolve(
        FocusSessionStatus? focusStatus)
    {
        return focusStatus switch
        {
            null => CompanionState.Idle,

            FocusSessionStatus.Running =>
                CompanionState.Focusing,

            FocusSessionStatus.Paused =>
                CompanionState.Resting,

            FocusSessionStatus.Completed =>
                CompanionState.Celebrating,

            FocusSessionStatus.EndedEarly =>
                CompanionState.Idle,

            _ => throw new ArgumentOutOfRangeException(
                nameof(focusStatus),
                focusStatus,
                "Invalid focus session status.")
        };
    }
}
