using System;
using System.Collections.Generic;
using System.Linq;
using LittleHours.Domain.Enums.Room;
using LittleHours.Domain.ValueObjects.Room;

namespace LittleHours.Domain.Aggregates.Room;

public sealed class RoomProfile
{
    private readonly List<RoomInventoryItem> _items = new();

    public Guid Id { get; private set; }

    public IReadOnlyList<RoomInventoryItem> Items =>
        _items.AsReadOnly();

    private RoomProfile()
    {
    }

    public static RoomProfile Create()
    {
        return new RoomProfile
        {
            Id = Guid.NewGuid()
        };
    }

    public bool Owns(Guid itemId)
    {
        return _items.Any(x => x.ItemId == itemId);
    }

    public bool Unlock(RoomItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var existing = _items.SingleOrDefault(
            x => x.ItemId == item.Id);

        if (existing is not null)
        {
            if (existing.Slot != item.Slot)
            {
                throw new InvalidOperationException(
                    "Item slot does not match the owned item.");
            }

            return false;
        }

        _items.Add(
            new RoomInventoryItem(
                item.Id,
                item.Slot));

        return true;
    }

    public bool Equip(Guid itemId)
    {
        var item = _items.SingleOrDefault(
            x => x.ItemId == itemId);

        if (item is null)
        {
            throw new InvalidOperationException(
                "Only owned items can be equipped.");
        }

        if (item.IsEquipped)
        {
            return false;
        }

        foreach (var existing in _items.Where(
            x => x.Slot == item.Slot && x.IsEquipped))
        {
            existing.Unequip();
        }

        item.Equip();

        return true;
    }

    public bool Unequip(RoomSlot slot)
    {
        if (!Enum.IsDefined(slot))
        {
            throw new ArgumentOutOfRangeException(nameof(slot));
        }

        var item = _items.SingleOrDefault(
            x => x.Slot == slot && x.IsEquipped);

        if (item is null)
        {
            return false;
        }

        item.Unequip();

        return true;
    }
}
