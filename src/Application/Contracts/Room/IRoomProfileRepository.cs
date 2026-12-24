using LittleHours.Domain.Aggregates.Room;

namespace LittleHours.Application.Contracts.Room;

public interface IRoomProfileRepository
{
    Task<RoomProfile?> GetAsync(
        CancellationToken cancellationToken = default);

    Task SaveAsync(
        RoomProfile profile,
        CancellationToken cancellationToken = default);
}
