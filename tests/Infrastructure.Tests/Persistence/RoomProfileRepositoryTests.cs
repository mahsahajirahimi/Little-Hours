using LittleHours.Application.UseCases.Room;
using LittleHours.Domain.Aggregates.Room;
using LittleHours.Domain.Enums.Room;
using LittleHours.Infrastructure.Persistence;
using LittleHours.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LittleHours.Infrastructure.Tests.Persistence;

public sealed class RoomProfileRepositoryTests
{
    private readonly RoomItemCatalog _catalog = new();

    [Fact]
    public async Task GetAsync_ReturnsNullWhenRoomDoesNotExist()
    {
        await using var connection = await CreateDatabaseAsync();
        await using var context = CreateContext(connection);

        var repository = new RoomProfileRepository(context);

        var result = await repository.GetAsync();

        Assert.Null(result);
    }

    [Fact]
    public async Task SaveAsync_PersistsRoomProfile()
    {
        await using var connection = await CreateDatabaseAsync();

        var profile = RoomProfile.Create();

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            await repository.SaveAsync(profile);
        }

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            var result = await repository.GetAsync();

            Assert.NotNull(result);
            Assert.Equal(profile.Id, result.Id);
        }
    }

    [Fact]
    public async Task SaveAsync_PersistsOwnedAndEquippedItems()
    {
        await using var connection = await CreateDatabaseAsync();

        var profile = RoomProfile.Create();

        var desk = _catalog.GetById(RoomItemCatalog.BasicDeskId);
        var chair = _catalog.GetById(RoomItemCatalog.BasicChairId);

        profile.Unlock(desk);
        profile.Unlock(chair);
        profile.Equip(desk.Id);

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            await repository.SaveAsync(profile);
        }

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            var result = await repository.GetAsync();

            Assert.NotNull(result);
            Assert.Equal(2, result.Items.Count);

            Assert.True(result.Items.Single(
                item => item.ItemId == desk.Id).IsEquipped);

            Assert.False(result.Items.Single(
                item => item.ItemId == chair.Id).IsEquipped);
        }
    }

    [Fact]
    public async Task SaveAsync_PersistsNewlyUnlockedItems()
    {
        await using var connection = await CreateDatabaseAsync();

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            var profile = RoomProfile.Create();

            profile.Unlock(
                _catalog.GetById(RoomItemCatalog.BasicDeskId));

            await repository.SaveAsync(profile);
        }

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            var profile = await repository.GetAsync();

            Assert.NotNull(profile);

            profile.Unlock(
                _catalog.GetById(RoomItemCatalog.OakDeskId));

            await repository.SaveAsync(profile);
        }

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            var profile = await repository.GetAsync();

            Assert.NotNull(profile);
            Assert.Equal(2, profile.Items.Count);
            Assert.True(profile.Owns(RoomItemCatalog.OakDeskId));
        }
    }

    [Fact]
    public async Task SaveAsync_PersistsEquipmentChanges()
    {
        await using var connection = await CreateDatabaseAsync();

        var basicDesk = _catalog.GetById(
            RoomItemCatalog.BasicDeskId);

        var oakDesk = _catalog.GetById(
            RoomItemCatalog.OakDeskId);

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            var profile = RoomProfile.Create();

            profile.Unlock(basicDesk);
            profile.Unlock(oakDesk);
            profile.Equip(basicDesk.Id);

            await repository.SaveAsync(profile);
        }

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            var profile = await repository.GetAsync();

            Assert.NotNull(profile);

            profile.Equip(oakDesk.Id);

            await repository.SaveAsync(profile);
        }

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            var profile = await repository.GetAsync();

            Assert.NotNull(profile);

            Assert.False(profile.Items.Single(
                item => item.ItemId == basicDesk.Id).IsEquipped);

            Assert.True(profile.Items.Single(
                item => item.ItemId == oakDesk.Id).IsEquipped);
        }
    }

    [Fact]
    public async Task SaveAsync_RejectsSecondRoomProfile()
    {
        await using var connection = await CreateDatabaseAsync();

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            await repository.SaveAsync(RoomProfile.Create());
        }

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            await Assert.ThrowsAsync<DbUpdateException>(
                () => repository.SaveAsync(RoomProfile.Create()));
        }
    }

    [Fact]
    public async Task GetOrCreateAsync_PreservesRoomAcrossContexts()
    {
        await using var connection = await CreateDatabaseAsync();

        Guid profileId;

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            var useCase = new RoomProfileManagementUseCase(
                repository,
                _catalog);

            var result = await useCase.GetOrCreateAsync();

            profileId = result.Id;

            Assert.Equal(4, result.Items.Count(
                item => item.IsEquipped));

            await useCase.UnequipAsync(RoomSlot.Desk);
        }

        await using (var context = CreateContext(connection))
        {
            var repository = new RoomProfileRepository(context);

            var useCase = new RoomProfileManagementUseCase(
                repository,
                _catalog);

            var result = await useCase.GetOrCreateAsync();

            Assert.Equal(profileId, result.Id);

            Assert.Equal(4, result.Items.Count(
                item => item.IsOwned));

            Assert.Equal(3, result.Items.Count(
                item => item.IsEquipped));

            Assert.DoesNotContain(
                result.Items,
                item => item.Slot == RoomSlot.Desk
                    && item.IsEquipped);
        }
    }

    private static FocusDbContext CreateContext(
        SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<FocusDbContext>()
            .UseSqlite(connection)
            .Options;

        return new FocusDbContext(options);
    }

    private static async Task<SqliteConnection> CreateDatabaseAsync()
    {
        var connection = new SqliteConnection(
            "Data Source=:memory:");

        try
        {
            await connection.OpenAsync();

            await using var context = CreateContext(connection);

            await context.Database.MigrateAsync();

            return connection;
        }
        catch
        {
            await connection.DisposeAsync();

            throw;
        }
    }
}
