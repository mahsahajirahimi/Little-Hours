using LittleHours.Domain.Aggregates.Rewards;
using LittleHours.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace LittleHours.Infrastructure.Persistence;

public sealed class FocusDbContext : DbContext
{
    public FocusDbContext(DbContextOptions<FocusDbContext> options)
        : base(options)
    {
    }

    public DbSet<FocusSessionRecord> FocusSessions =>
        Set<FocusSessionRecord>();

    public DbSet<RewardWallet> RewardWallets =>
        Set<RewardWallet>();

    public DbSet<CompanionProfileRecord> CompanionProfiles =>
        Set<CompanionProfileRecord>();

    public DbSet<LittleHours.Domain.Aggregates.Room.RoomProfile> RoomProfiles =>
        Set<LittleHours.Domain.Aggregates.Room.RoomProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(FocusDbContext).Assembly);
    }
}
