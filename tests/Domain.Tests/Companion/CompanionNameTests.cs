using System;
using LittleHours.Domain.ValueObjects.Companion;
using Xunit;

namespace LittleHours.Domain.Tests.Companion;

public sealed class CompanionNameTests
{
    [Fact]
    public void Create_ShouldNormalizeName()
    {
        var name = CompanionName.Create("  Milo  ");

        Assert.Equal("Milo", name.Value);
    }

    [Fact]
    public void CompanionNames_ShouldHaveValueEquality()
    {
        var first = CompanionName.Create("Milo");
        var second = CompanionName.Create(" Milo ");

        Assert.Equal(first, second);
    }

    [Fact]
    public void Create_ShouldAcceptMaximumLength()
    {
        var value = new string('a', CompanionName.MaxLength);

        var name = CompanionName.Create(value);

        Assert.Equal(value, name.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_ShouldRejectEmptyName(string? value)
    {
        Assert.Throws<ArgumentException>(
            () => CompanionName.Create(value!));
    }

    [Fact]
    public void Create_ShouldRejectNameBeyondMaximumLength()
    {
        var value = new string(
            'a',
            CompanionName.MaxLength + 1);

        Assert.Throws<ArgumentException>(
            () => CompanionName.Create(value));
    }
}
