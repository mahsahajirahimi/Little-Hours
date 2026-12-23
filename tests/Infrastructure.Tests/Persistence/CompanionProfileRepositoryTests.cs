using System;
using System.Threading.Tasks;
using LittleHours.Application.UseCases.Companion;
using LittleHours.Domain.Aggregates.Companion;
using LittleHours.Infrastructure.Persistence;
using LittleHours.Infrastructure.Persistence.Entities;
using LittleHours.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LittleHours.Infrastructure.Tests.Persistence;

public sealed class CompanionProfileRepositoryTests
{
    private static DbContextOptions<FocusDbContext> CreateOptions(
        SqliteConnection connection)
    {
        return new DbContextOptionsBuilder<FocusDbContext>()
            .UseSqlite(connection)
            .Options;
    }

    [Fact]
    public async Task GetAsync_ShouldReturnNullWithoutProfile()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        await using var context =
            new FocusDbContext(CreateOptions(connection));

        await context.Database.MigrateAsync();

        var repository = new CompanionProfileRepository(context);

        var profile = await repository.GetAsync();

        Assert.Null(profile);
    }

    [Fact]
    public async Task SaveAsync_ShouldPersistCompanionAcrossContexts()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = CreateOptions(connection);
        var original = CompanionProfile.Create("Milo");

        await using (var context = new FocusDbContext(options))
        {
            await context.Database.MigrateAsync();

            var repository = new CompanionProfileRepository(context);

            await repository.SaveAsync(original);
        }

        await using (var context = new FocusDbContext(options))
        {
            var repository = new CompanionProfileRepository(context);

            var restored = await repository.GetAsync();

            Assert.NotNull(restored);
            Assert.Equal(original.Id, restored!.Id);
            Assert.Equal("Milo", restored.Name.Value);
        }
    }

    [Fact]
    public async Task RenameAsync_ShouldPersistUpdatedName()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = CreateOptions(connection);
        Guid profileId;

        await using (var context = new FocusDbContext(options))
        {
            await context.Database.MigrateAsync();

            var useCase = new CompanionProfileManagementUseCase(
                new CompanionProfileRepository(context));

            var original = await useCase.GetOrCreateAsync();
            profileId = original.Id;

            await useCase.RenameAsync("Luna");
        }

        await using (var context = new FocusDbContext(options))
        {
            var useCase = new CompanionProfileManagementUseCase(
                new CompanionProfileRepository(context));

            var restored = await useCase.GetOrCreateAsync();

            Assert.Equal(profileId, restored.Id);
            Assert.Equal("Luna", restored.Name);

            Assert.Equal(
                1,
                await context.CompanionProfiles.CountAsync());
        }
    }

    [Fact]
    public async Task SaveAsync_ShouldRejectDifferentProfile()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        await using var context =
            new FocusDbContext(CreateOptions(connection));

        await context.Database.MigrateAsync();

        var repository = new CompanionProfileRepository(context);

        var original = CompanionProfile.Create("Milo");

        await repository.SaveAsync(original);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => repository.SaveAsync(
                CompanionProfile.Create("Luna")));

        var persisted = await repository.GetAsync();

        Assert.NotNull(persisted);
        Assert.Equal(original.Id, persisted!.Id);
        Assert.Equal("Milo", persisted.Name.Value);
    }

    [Fact]
    public async Task Database_ShouldRejectInvalidProfileSlot()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        await using var context =
            new FocusDbContext(CreateOptions(connection));

        await context.Database.MigrateAsync();

        context.CompanionProfiles.Add(
            new CompanionProfileRecord
            {
                Slot = 2,
                Id = Guid.NewGuid(),
                Name = "Luna"
            });

        await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Database_ShouldRejectDuplicateProfileSlot()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = CreateOptions(connection);

        await using (var context = new FocusDbContext(options))
        {
            await context.Database.MigrateAsync();

            var repository = new CompanionProfileRepository(context);

            await repository.SaveAsync(
                CompanionProfile.Create("Milo"));
        }

        await using (var context = new FocusDbContext(options))
        {
            context.CompanionProfiles.Add(
                new CompanionProfileRecord
                {
                    Slot = 1,
                    Id = Guid.NewGuid(),
                    Name = "Luna"
                });

            await Assert.ThrowsAsync<DbUpdateException>(
                () => context.SaveChangesAsync());
        }

        await using (var context = new FocusDbContext(options))
        {
            Assert.Equal(
                1,
                await context.CompanionProfiles.CountAsync());
        }
    }
}
