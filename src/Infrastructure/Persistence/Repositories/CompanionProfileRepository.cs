using System;
using System.Threading;
using System.Threading.Tasks;
using LittleHours.Application.Contracts.Companion;
using LittleHours.Domain.Aggregates.Companion;
using LittleHours.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace LittleHours.Infrastructure.Persistence.Repositories;

public sealed class CompanionProfileRepository
    : ICompanionProfileRepository
{
    private readonly FocusDbContext _dbContext;

    public CompanionProfileRepository(FocusDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CompanionProfile?> GetAsync(
        CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.CompanionProfiles
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);

        return record is null
            ? null
            : CompanionProfile.Rehydrate(
                record.Id,
                record.Name);
    }

    public async Task SaveAsync(
        CompanionProfile profile,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var record = await _dbContext.CompanionProfiles
            .SingleOrDefaultAsync(cancellationToken);

        if (record is null)
        {
            record = new CompanionProfileRecord
            {
                Id = profile.Id,
                Name = profile.Name.Value
            };

            await _dbContext.CompanionProfiles.AddAsync(
                record,
                cancellationToken);
        }
        else
        {
            if (record.Id != profile.Id)
            {
                throw new InvalidOperationException(
                    "A different companion profile already exists.");
            }

            record.Name = profile.Name.Value;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
