using System.Threading;
using System.Threading.Tasks;
using LittleHours.Application.Contracts.Rewards;
using LittleHours.Domain.Aggregates.Rewards;
using Microsoft.EntityFrameworkCore;

namespace LittleHours.Infrastructure.Persistence.Repositories;

public sealed class RewardWalletRepository
    : IRewardWalletRepository
{
    private readonly FocusDbContext _dbContext;

    public RewardWalletRepository(FocusDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<RewardWallet?> GetAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.RewardWallets
            .Include(x => x.Credits)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task SaveAsync(
        RewardWallet wallet,
        CancellationToken cancellationToken = default)
    {
        if (_dbContext.Entry(wallet).State == EntityState.Detached)
        {
            await _dbContext.RewardWallets.AddAsync(
                wallet,
                cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
