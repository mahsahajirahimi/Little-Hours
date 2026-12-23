using System;
using LittleHours.Domain.Aggregates.Companion;
using Xunit;

namespace LittleHours.Domain.Tests.Companion;

public sealed class CompanionProfileTests
{
    [Fact]
    public void Create_ShouldCreateProfileWithIdentity()
    {
        var companion = CompanionProfile.Create("Milo");

        Assert.NotEqual(Guid.Empty, companion.Id);
        Assert.Equal("Milo", companion.Name.Value);
    }

    [Fact]
    public void Rename_ShouldUpdateNameWithoutChangingIdentity()
    {
        var companion = CompanionProfile.Create("Milo");
        var originalId = companion.Id;

        companion.Rename("Luna");

        Assert.Equal("Luna", companion.Name.Value);
        Assert.Equal(originalId, companion.Id);
    }

    [Fact]
    public void Rename_ShouldPreserveNameWhenInputIsInvalid()
    {
        var companion = CompanionProfile.Create("Milo");

        Assert.Throws<ArgumentException>(
            () => companion.Rename("   "));

        Assert.Equal("Milo", companion.Name.Value);
    }

    [Fact]
    public void Rehydrate_ShouldRestoreIdentityAndName()
    {
        var id = Guid.NewGuid();

        var companion = CompanionProfile.Rehydrate(
            id,
            "Milo");

        Assert.Equal(id, companion.Id);
        Assert.Equal("Milo", companion.Name.Value);
    }

    [Fact]
    public void Rehydrate_ShouldRejectEmptyIdentity()
    {
        Assert.Throws<ArgumentException>(
            () => CompanionProfile.Rehydrate(
                Guid.Empty,
                "Milo"));
    }
}
