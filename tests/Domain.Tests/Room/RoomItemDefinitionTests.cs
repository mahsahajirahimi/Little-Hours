using System;
using LittleHours.Domain.Enums.Room;
using LittleHours.Domain.ValueObjects.Room;
using Xunit;

namespace LittleHours.Domain.Tests.Room;

public sealed class RoomItemDefinitionTests
{
    [Fact]
    public void Create_ShouldCreateValidItem()
    {
        var id = Guid.NewGuid();

        var item = RoomItemDefinition.Create(
            id,
            " Wooden Desk ",
            RoomSlot.Desk,
            50);

        Assert.Equal(id, item.Id);
        Assert.Equal("Wooden Desk", item.Name);
        Assert.Equal(RoomSlot.Desk, item.Slot);
        Assert.Equal(50, item.Price);
    }

    [Fact]
    public void Create_ShouldAllowFreeItems()
    {
        var item = RoomItemDefinition.Create(
            Guid.NewGuid(),
            "Basic Desk",
            RoomSlot.Desk,
            0);

        Assert.Equal(0, item.Price);
    }

    [Fact]
    public void Create_ShouldRejectNegativePrice()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => RoomItemDefinition.Create(
                Guid.NewGuid(),
                "Desk",
                RoomSlot.Desk,
                -1));
    }

    [Fact]
    public void Create_ShouldRejectEmptyId()
    {
        Assert.Throws<ArgumentException>(
            () => RoomItemDefinition.Create(
                Guid.Empty,
                "Desk",
                RoomSlot.Desk,
                50));
    }

    [Fact]
    public void Create_ShouldRejectInvalidSlot()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => RoomItemDefinition.Create(
                Guid.NewGuid(),
                "Desk",
                (RoomSlot)999,
                50));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_ShouldRejectInvalidName(string? name)
    {
        Assert.Throws<ArgumentException>(
            () => RoomItemDefinition.Create(
                Guid.NewGuid(),
                name!,
                RoomSlot.Desk,
                50));
    }
}
