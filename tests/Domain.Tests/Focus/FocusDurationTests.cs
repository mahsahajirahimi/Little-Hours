using LittleHours.Domain.ValueObjects.Focus;

namespace Domain.Tests.Focus;

public sealed class FocusDurationTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(241)]
    public void FromMinutes_RejectsInvalidDuration(int minutes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FocusDuration.FromMinutes(minutes));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(25)]
    [InlineData(240)]
    public void FromMinutes_AcceptsValidDuration(int minutes)
    {
        var duration = FocusDuration.FromMinutes(minutes);

        Assert.Equal(TimeSpan.FromMinutes(minutes), duration.Value);
    }

    [Fact]
    public void SameDurationValues_AreEqual()
    {
        var first = FocusDuration.FromMinutes(25);
        var second = FocusDuration.FromMinutes(25);

        Assert.Equal(first, second);
    }
}