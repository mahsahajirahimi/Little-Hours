using LittleHours.Domain.Aggregates.Focus;
using LittleHours.Domain.Enums.Focus;
using LittleHours.Domain.ValueObjects.Focus;

namespace Domain.Tests.Focus;

public sealed class FocusSessionTests
{
    private static readonly DateTimeOffset StartTime =
        new(2026, 12, 13, 9, 0, 0, TimeSpan.Zero);

    private static FocusSession CreateSession()
    {
        return FocusSession.Start(
            "Study",
            FocusDuration.FromMinutes(25),
            StartTime);
    }

    [Fact]
    public void Start_CreatesRunningSession()
    {
        var session = FocusSession.Start(
            "  Study  ",
            FocusDuration.FromMinutes(25),
            StartTime);

        Assert.NotEqual(Guid.Empty, session.Id);
        Assert.Equal("Study", session.Activity);
        Assert.Equal(FocusSessionStatus.Running, session.Status);
        Assert.Equal(StartTime, session.StartedAt);
        Assert.Null(session.EndedAt);
        Assert.Equal(TimeSpan.Zero, session.AccumulatedFocusTime);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Start_RejectsEmptyActivity(string activity)
    {
        Assert.Throws<ArgumentException>(() =>
            FocusSession.Start(
                activity,
                FocusDuration.FromMinutes(25),
                StartTime));
    }

    [Fact]
    public void Start_RejectsActivityOver100Characters()
    {
        Assert.Throws<ArgumentException>(() =>
            FocusSession.Start(
                new string('A', 101),
                FocusDuration.FromMinutes(25),
                StartTime));
    }

    [Fact]
    public void RunningSession_TracksElapsedFocusTime()
    {
        var session = CreateSession();

        var elapsed = session.GetFocusedTime(
            StartTime.AddMinutes(10));

        Assert.Equal(TimeSpan.FromMinutes(10), elapsed);
    }

    [Fact]
    public void Pause_StopsAccumulatingFocusTime()
    {
        var session = CreateSession();

        session.Pause(StartTime.AddMinutes(10));

        Assert.Equal(FocusSessionStatus.Paused, session.Status);

        Assert.Equal(
            TimeSpan.FromMinutes(10),
            session.GetFocusedTime(StartTime.AddMinutes(20)));
    }

    [Fact]
    public void Resume_ExcludesPausedTime()
    {
        var session = CreateSession();

        session.Pause(StartTime.AddMinutes(10));
        session.Resume(StartTime.AddMinutes(20));

        Assert.Equal(
            TimeSpan.FromMinutes(15),
            session.GetFocusedTime(StartTime.AddMinutes(25)));
    }

    [Fact]
    public void Pause_CannotBeCalledTwice()
    {
        var session = CreateSession();

        session.Pause(StartTime.AddMinutes(5));

        Assert.Throws<InvalidOperationException>(() =>
            session.Pause(StartTime.AddMinutes(6)));
    }

    [Fact]
    public void Resume_RequiresPausedSession()
    {
        var session = CreateSession();

        Assert.Throws<InvalidOperationException>(() =>
            session.Resume(StartTime.AddMinutes(5)));
    }

    [Fact]
    public void Complete_RejectsInsufficientFocusTime()
    {
        var session = CreateSession();

        Assert.Throws<InvalidOperationException>(() =>
            session.Complete(StartTime.AddMinutes(20)));

        Assert.Equal(FocusSessionStatus.Running, session.Status);
    }

    [Fact]
    public void Complete_FinishesSessionAfterTarget()
    {
        var session = CreateSession();

        session.Complete(StartTime.AddMinutes(25));

        Assert.Equal(FocusSessionStatus.Completed, session.Status);
        Assert.Equal(StartTime.AddMinutes(25), session.EndedAt);

        Assert.Equal(
            TimeSpan.FromMinutes(25),
            session.GetFocusedTime(StartTime.AddMinutes(40)));
    }

    [Fact]
    public void Complete_CanFinishPausedSessionAfterTarget()
    {
        var session = CreateSession();

        session.Pause(StartTime.AddMinutes(25));
        session.Complete(StartTime.AddMinutes(30));

        Assert.Equal(FocusSessionStatus.Completed, session.Status);
        Assert.Equal(TimeSpan.FromMinutes(25), session.AccumulatedFocusTime);
    }

    [Fact]
    public void EndEarly_PreservesActualFocusedTime()
    {
        var session = CreateSession();

        session.EndEarly(StartTime.AddMinutes(12));

        Assert.Equal(FocusSessionStatus.EndedEarly, session.Status);
        Assert.Equal(TimeSpan.FromMinutes(12), session.AccumulatedFocusTime);
        Assert.Equal(StartTime.AddMinutes(12), session.EndedAt);
    }

    [Fact]
    public void EndEarly_RejectsSessionThatReachedTarget()
    {
        var session = CreateSession();

        Assert.Throws<InvalidOperationException>(() =>
            session.EndEarly(StartTime.AddMinutes(25)));
    }

    [Fact]
    public void FinishedSession_CannotResumeOrPause()
    {
        var session = CreateSession();

        session.Complete(StartTime.AddMinutes(25));

        Assert.Throws<InvalidOperationException>(() =>
            session.Resume(StartTime.AddMinutes(26)));

        Assert.Throws<InvalidOperationException>(() =>
            session.Pause(StartTime.AddMinutes(26)));
    }

    [Fact]
    public void StateTransitions_RejectBackdatedTimestamps()
    {
        var session = CreateSession();

        session.Pause(StartTime.AddMinutes(10));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            session.Resume(StartTime.AddMinutes(9)));

        Assert.Equal(FocusSessionStatus.Paused, session.Status);
    }

    [Fact]
    public void RemainingTime_NeverBecomesNegative()
    {
        var session = CreateSession();

        Assert.Equal(
            TimeSpan.FromMinutes(15),
            session.GetRemainingTime(StartTime.AddMinutes(10)));

        Assert.Equal(
            TimeSpan.Zero,
            session.GetRemainingTime(StartTime.AddMinutes(30)));
    }

    [Fact]
    public void Rehydrate_RunningSession_RestoresCurrentFocusSegment()
    {
        var id = Guid.NewGuid();
        var resumedAt = StartTime.AddMinutes(10);

        var session = FocusSession.Rehydrate(
            id,
            "Study",
            FocusDuration.FromMinutes(25),
            FocusSessionStatus.Running,
            StartTime,
            null,
            resumedAt,
            TimeSpan.FromMinutes(5));

        Assert.Equal(id, session.Id);

        Assert.Equal(
            TimeSpan.FromMinutes(10),
            session.GetFocusedTime(resumedAt.AddMinutes(5)));
    }

    [Fact]
    public void Rehydrate_PausedSession_DoesNotAccumulateTime()
    {
        var pausedAt = StartTime.AddMinutes(15);

        var session = FocusSession.Rehydrate(
            Guid.NewGuid(),
            "Study",
            FocusDuration.FromMinutes(25),
            FocusSessionStatus.Paused,
            StartTime,
            null,
            pausedAt,
            TimeSpan.FromMinutes(10));

        Assert.Equal(
            TimeSpan.FromMinutes(10),
            session.GetFocusedTime(StartTime.AddMinutes(30)));

        session.Resume(StartTime.AddMinutes(30));

        Assert.Equal(
            TimeSpan.FromMinutes(15),
            session.GetFocusedTime(StartTime.AddMinutes(35)));
    }

    [Fact]
    public void Rehydrate_CompletedSession_PreservesFinalState()
    {
        var endedAt = StartTime.AddMinutes(30);

        var session = FocusSession.Rehydrate(
            Guid.NewGuid(),
            "Study",
            FocusDuration.FromMinutes(25),
            FocusSessionStatus.Completed,
            StartTime,
            endedAt,
            endedAt,
            TimeSpan.FromMinutes(30));

        Assert.Equal(FocusSessionStatus.Completed, session.Status);

        Assert.Equal(
            TimeSpan.FromMinutes(30),
            session.GetFocusedTime(endedAt.AddMinutes(10)));
    }

    [Fact]
    public void Rehydrate_RejectsCompletedSessionWithoutEndTime()
    {
        Assert.Throws<ArgumentException>(() =>
            FocusSession.Rehydrate(
                Guid.NewGuid(),
                "Study",
                FocusDuration.FromMinutes(25),
                FocusSessionStatus.Completed,
                StartTime,
                null,
                StartTime.AddMinutes(25),
                TimeSpan.FromMinutes(25)));
    }

    [Fact]
    public void Rehydrate_RejectsFocusTimeGreaterThanElapsedTime()
    {
        Assert.Throws<ArgumentException>(() =>
            FocusSession.Rehydrate(
                Guid.NewGuid(),
                "Study",
                FocusDuration.FromMinutes(25),
                FocusSessionStatus.Running,
                StartTime,
                null,
                StartTime.AddMinutes(10),
                TimeSpan.FromMinutes(11)));
    }
}