using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LittleHours.Infrastructure.Persistence.Factories;

public sealed class FocusDbContextFactory
    : IDesignTimeDbContextFactory<FocusDbContext>
{
    public FocusDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<FocusDbContext>()
            .UseSqlite(FocusDatabase.GetDefaultConnectionString())
            .Options;

        return new FocusDbContext(options);
    }
}
