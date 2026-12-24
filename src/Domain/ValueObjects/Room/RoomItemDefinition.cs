using System;
using LittleHours.Domain.Enums.Room;

namespace LittleHours.Domain.ValueObjects.Room;

public sealed record RoomItemDefinition
{
    public Guid Id { get; }

    public string Name { get; }

    public RoomSlot Slot { get; }

    public int Price { get; }

    private RoomItemDefinition(
        Guid id,
        string name,
        RoomSlot slot,
        int price)
    {
        Id = id;
        Name = name;
        Slot = slot;
        Price = price;
    }

    public static RoomItemDefinition Create(
        Guid id,
        string name,
        RoomSlot slot,
        int price)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                "Item ID cannot be empty.",
                nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Item name cannot be empty.",
                nameof(name));
        }

        if (!Enum.IsDefined(slot))
        {
            throw new ArgumentOutOfRangeException(nameof(slot));
        }

        if (price < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(price));
        }

        return new RoomItemDefinition(
            id,
            name.Trim(),
            slot,
            price);
    }
}
