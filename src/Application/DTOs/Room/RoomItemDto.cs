using LittleHours.Domain.Enums.Room;

namespace LittleHours.Application.DTOs.Room;

public sealed record RoomItemDto(
    Guid Id,
    string Name,
    RoomSlot Slot,
    int Price,
    bool IsOwned,
    bool IsEquipped);
