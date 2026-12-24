using System;
using LittleHours.Domain.Enums.Room;

namespace LittleHours.Domain.Aggregates.Room;

public sealed class RoomInventoryItem
{
    public Guid ItemId { get; private set; }

    public RoomSlot Slot { get; private set; }

    public bool IsEquipped { get; private set; }

    private RoomInventoryItem()
    {
    }

    internal RoomInventoryItem(
        Guid itemId,
        RoomSlot slot)
    {
        ItemId = itemId;
        Slot = slot;
    }

    internal void Equip()
    {
        IsEquipped = true;
    }

    internal void Unequip()
    {
        IsEquipped = false;
    }
}
