using LittleHours.Application.UseCases.Room;
using LittleHours.Domain.Enums.Room;
using Xunit;

namespace LittleHours.Application.Tests.Room;

public sealed class RoomItemCatalogTests
{
    private readonly RoomItemCatalog _catalog = new();

    [Fact]
    public void GetAll_ReturnsEightItems()
    {
        Assert.Equal(8, _catalog.GetAll().Count);
    }

    [Fact]
    public void GetAll_ReturnsUniqueIds()
    {
        var items = _catalog.GetAll();

        Assert.Equal(
            items.Count,
            items.Select(item => item.Id).Distinct().Count());
    }

    [Fact]
    public void GetStarterItems_ReturnsOneFreeItemPerSlot()
    {
        var items = _catalog.GetStarterItems();

        Assert.Equal(4, items.Count);

        Assert.All(items, item => Assert.Equal(0, item.Price));

        Assert.Equal(
            Enum.GetValues<RoomSlot>().Length,
            items.Select(item => item.Slot).Distinct().Count());
    }

    [Fact]
    public void GetById_ReturnsMatchingItem()
    {
        var item = _catalog.GetById(RoomItemCatalog.OakDeskId);

        Assert.Equal("Oak Desk", item.Name);
        Assert.Equal(RoomSlot.Desk, item.Slot);
        Assert.Equal(60, item.Price);
    }

    [Fact]
    public void GetById_ThrowsForUnknownItem()
    {
        Assert.Throws<KeyNotFoundException>(
            () => _catalog.GetById(Guid.NewGuid()));
    }

    [Fact]
    public void GetAll_ReturnsStableItemIds()
    {
        var first = _catalog.GetAll().Select(item => item.Id);

        var second = new RoomItemCatalog()
            .GetAll()
            .Select(item => item.Id);

        Assert.Equal(first, second);
    }
}
