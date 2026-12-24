using LittleHours.Application.Contracts.Room;
using LittleHours.Application.UseCases.Room;
using LittleHours.Domain.Aggregates.Room;
using LittleHours.Domain.Enums.Room;
using Xunit;

namespace LittleHours.Application.Tests.Room;

public sealed class RoomProfileManagementUseCaseTests
{
    private readonly FakeRoomProfileRepository _repository = new();
    private readonly RoomItemCatalog _catalog = new();

    private RoomProfileManagementUseCase CreateUseCase()
    {
        return new RoomProfileManagementUseCase(
            _repository, _catalog);
    }

    [Fact]
    public async Task GetOrCreateAsync_CreatesRoomWithStarterItems()
    {
        var result = await CreateUseCase().GetOrCreateAsync();

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(8, result.Items.Count);
        Assert.Equal(4, result.Items.Count(item => item.IsOwned));
        Assert.Equal(4, result.Items.Count(item => item.IsEquipped));
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task GetOrCreateAsync_DoesNotUnlockPaidItems()
    {
        var result = await CreateUseCase().GetOrCreateAsync();

        var paidItems = result.Items.Where(item => item.Price > 0);

        Assert.All(paidItems, item =>
        {
            Assert.False(item.IsOwned);
            Assert.False(item.IsEquipped);
        });
    }

    [Fact]
    public async Task GetOrCreateAsync_ReusesExistingRoom()
    {
        var useCase = CreateUseCase();

        var first = await useCase.GetOrCreateAsync();
        var second = await useCase.GetOrCreateAsync();

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task EquipAsync_ThrowsForUnownedItem()
    {
        var useCase = CreateUseCase();

        await useCase.GetOrCreateAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => useCase.EquipAsync(RoomItemCatalog.OakDeskId));

        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task EquipAsync_ThrowsForUnknownItem()
    {
        var useCase = CreateUseCase();

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => useCase.EquipAsync(Guid.NewGuid()));

        Assert.Equal(0, _repository.SaveCount);
    }

    [Fact]
    public async Task EquipAsync_DoesNotSaveWhenAlreadyEquipped()
    {
        var useCase = CreateUseCase();

        await useCase.GetOrCreateAsync();

        await useCase.EquipAsync(RoomItemCatalog.BasicDeskId);

        Assert.Equal(1, _repository.SaveCount);
    }

    [Fact]
    public async Task EquipAsync_ReplacesItemInSameSlot()
    {
        var useCase = CreateUseCase();

        await useCase.GetOrCreateAsync();

        _repository.Profile!.Unlock(
            _catalog.GetById(RoomItemCatalog.OakDeskId));

        var result = await useCase.EquipAsync(
            RoomItemCatalog.OakDeskId);

        var deskItems = result.Items
            .Where(item => item.Slot == RoomSlot.Desk)
            .ToList();

        Assert.Single(deskItems.Where(item => item.IsEquipped));

        Assert.True(deskItems.Single(
            item => item.Id == RoomItemCatalog.OakDeskId).IsEquipped);

        Assert.False(deskItems.Single(
            item => item.Id == RoomItemCatalog.BasicDeskId).IsEquipped);

        Assert.Equal(2, _repository.SaveCount);
    }

    [Fact]
    public async Task UnequipAsync_RemovesItemFromSlot()
    {
        var useCase = CreateUseCase();

        await useCase.GetOrCreateAsync();

        var result = await useCase.UnequipAsync(RoomSlot.Desk);

        var desk = result.Items.Single(
            item => item.Id == RoomItemCatalog.BasicDeskId);

        Assert.True(desk.IsOwned);
        Assert.False(desk.IsEquipped);

        Assert.Equal(2, _repository.SaveCount);
    }

    [Fact]
    public async Task UnequipAsync_DoesNotSaveEmptySlot()
    {
        var useCase = CreateUseCase();

        await useCase.GetOrCreateAsync();

        await useCase.UnequipAsync(RoomSlot.Desk);
        await useCase.UnequipAsync(RoomSlot.Desk);

        Assert.Equal(2, _repository.SaveCount);
    }

    [Fact]
    public async Task GetOrCreateAsync_PreservesUnequippedItems()
    {
        var useCase = CreateUseCase();

        await useCase.GetOrCreateAsync();
        await useCase.UnequipAsync(RoomSlot.Plant);

        var result = await useCase.GetOrCreateAsync();

        Assert.DoesNotContain(
            result.Items,
            item => item.Slot == RoomSlot.Plant && item.IsEquipped);

        Assert.Equal(2, _repository.SaveCount);
    }

    private sealed class FakeRoomProfileRepository
        : IRoomProfileRepository
    {
        public RoomProfile? Profile { get; private set; }

        public int SaveCount { get; private set; }

        public Task<RoomProfile?> GetAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Profile);
        }

        public Task SaveAsync(
            RoomProfile profile,
            CancellationToken cancellationToken = default)
        {
            Profile = profile;
            SaveCount++;

            return Task.CompletedTask;
        }
    }
}
