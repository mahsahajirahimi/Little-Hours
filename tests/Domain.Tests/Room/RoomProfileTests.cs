using System;
using System.Linq;
using LittleHours.Domain.Aggregates.Room;
using LittleHours.Domain.Enums.Room;
using LittleHours.Domain.ValueObjects.Room;
using Xunit;

namespace LittleHours.Domain.Tests.Room;

public sealed class RoomProfileTests
{
    private static RoomItemDefinition CreateItem(RoomSlot slot)
    {
        return RoomItemDefinition.Create(
            Guid.NewGuid(),
            "Test Item",
            slot,
            25);
    }

    [Fact]
    public void Create_ShouldCreateEmptyRoom()
    {
        var room = RoomProfile.Create();

        Assert.NotEqual(Guid.Empty, room.Id);
        Assert.Empty(room.Items);
    }

    [Fact]
    public void Unlock_ShouldAddNewItemToInventory()
    {
        var room = RoomProfile.Create();
        var item = CreateItem(RoomSlot.Desk);

        var unlocked = room.Unlock(item);

        Assert.True(unlocked);
        Assert.True(room.Owns(item.Id));

        var owned = Assert.Single(room.Items);

        Assert.Equal(item.Id, owned.ItemId);
        Assert.False(owned.IsEquipped);
    }

    [Fact]
    public void Unlock_ShouldNotAddDuplicateItem()
    {
        var room = RoomProfile.Create();
        var item = CreateItem(RoomSlot.Desk);

        Assert.True(room.Unlock(item));
        Assert.False(room.Unlock(item));
        Assert.Single(room.Items);
    }

    [Fact]
    public void Equip_ShouldActivateOwnedItem()
    {
        var room = RoomProfile.Create();
        var item = CreateItem(RoomSlot.Desk);

        room.Unlock(item);

        Assert.True(room.Equip(item.Id));
        Assert.True(Assert.Single(room.Items).IsEquipped);
    }

    [Fact]
    public void Equip_ShouldReplaceItemInSameSlot()
    {
        var room = RoomProfile.Create();

        var first = CreateItem(RoomSlot.Chair);
        var second = CreateItem(RoomSlot.Chair);

        room.Unlock(first);
        room.Unlock(second);

        room.Equip(first.Id);
        room.Equip(second.Id);

        Assert.False(
            room.Items.Single(x => x.ItemId == first.Id)
                .IsEquipped);

        Assert.True(
            room.Items.Single(x => x.ItemId == second.Id)
                .IsEquipped);

        Assert.Equal(2, room.Items.Count);
    }

    [Fact]
    public void Equip_ShouldPreserveItemsInDifferentSlots()
    {
        var room = RoomProfile.Create();

        var desk = CreateItem(RoomSlot.Desk);
        var plant = CreateItem(RoomSlot.Plant);

        room.Unlock(desk);
        room.Unlock(plant);

        room.Equip(desk.Id);
        room.Equip(plant.Id);

        Assert.Equal(
            2,
            room.Items.Count(x => x.IsEquipped));
    }

    [Fact]
    public void Equip_ShouldRejectUnownedItem()
    {
        var room = RoomProfile.Create();

        Assert.Throws<InvalidOperationException>(
            () => room.Equip(Guid.NewGuid()));
    }

    [Fact]
    public void Equip_ShouldBeIdempotent()
    {
        var room = RoomProfile.Create();
        var item = CreateItem(RoomSlot.Desk);

        room.Unlock(item);

        Assert.True(room.Equip(item.Id));
        Assert.False(room.Equip(item.Id));
    }

    [Fact]
    public void Unequip_ShouldRemoveItemWithoutLosingOwnership()
    {
        var room = RoomProfile.Create();
        var item = CreateItem(RoomSlot.Plant);

        room.Unlock(item);
        room.Equip(item.Id);

        Assert.True(room.Unequip(RoomSlot.Plant));
        Assert.False(room.Unequip(RoomSlot.Plant));

        Assert.True(room.Owns(item.Id));
        Assert.False(Assert.Single(room.Items).IsEquipped);
    }
}
