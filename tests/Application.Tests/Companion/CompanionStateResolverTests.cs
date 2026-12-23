using System;
using LittleHours.Application.UseCases.Companion;
using LittleHours.Domain.Enums.Companion;
using LittleHours.Domain.Enums.Focus;
using Xunit;

namespace LittleHours.Application.Tests.Companion;

public sealed class CompanionStateResolverTests
{
    [Fact]
    public void Resolve_ShouldReturnIdleWithoutSession()
    {
        var state = CompanionStateResolver.Resolve(null);

        Assert.Equal(CompanionState.Idle, state);
    }

    [Theory]
    [InlineData(
        FocusSessionStatus.Running,
        CompanionState.Focusing)]
    [InlineData(
        FocusSessionStatus.Paused,
        CompanionState.Resting)]
    [InlineData(
        FocusSessionStatus.Completed,
        CompanionState.Celebrating)]
    [InlineData(
        FocusSessionStatus.EndedEarly,
        CompanionState.Idle)]
    public void Resolve_ShouldReturnExpectedCompanionState(
        FocusSessionStatus focusStatus,
        CompanionState expected)
    {
        var result = CompanionStateResolver.Resolve(focusStatus);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void Resolve_ShouldRejectInvalidFocusStatus()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CompanionStateResolver.Resolve(
                (FocusSessionStatus)999));
    }
}
