using LittleHours.Application.Contracts.Room;
using LittleHours.Domain.Aggregates.Room;
using Microsoft.EntityFrameworkCore;

namespace LittleHours.Infrastructure.Persistence.Repositories;

public sealed class RoomProfileRepository
    : IRoomProfileRepository
{
    private readonly FocusDbContext _dbContext;

    public RoomProfileRepository(FocusDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<RoomProfile?> GetAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.RoomProfiles
            .Include(profile => profile.Items)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task SaveAsync(
        RoomProfile profile,
        CancellationToken cancellationToken = default)
    {
        if (_dbContext.Entry(profile).State == EntityState.Detached)
        {
            await _dbContext.RoomProfiles.AddAsync(
                profile,
                cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
