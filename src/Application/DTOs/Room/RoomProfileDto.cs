namespace LittleHours.Application.DTOs.Room;

public sealed record RoomProfileDto(
    Guid Id,
    IReadOnlyList<RoomItemDto> Items);
