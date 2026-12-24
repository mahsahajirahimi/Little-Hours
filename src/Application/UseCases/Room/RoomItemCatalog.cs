using LittleHours.Domain.Enums.Room;
using LittleHours.Domain.ValueObjects.Room;

namespace LittleHours.Application.UseCases.Room;

public sealed class RoomItemCatalog
{
    public static readonly Guid BasicDeskId =
        Guid.Parse("10000000-0000-0000-0000-000000000001");

    public static readonly Guid OakDeskId =
        Guid.Parse("10000000-0000-0000-0000-000000000002");

    public static readonly Guid BasicChairId =
        Guid.Parse("10000000-0000-0000-0000-000000000003");

    public static readonly Guid CozyChairId =
        Guid.Parse("10000000-0000-0000-0000-000000000004");

    public static readonly Guid SimplePrintId =
        Guid.Parse("10000000-0000-0000-0000-000000000005");

    public static readonly Guid MoonPrintId =
        Guid.Parse("10000000-0000-0000-0000-000000000006");

    public static readonly Guid SmallPlantId =
        Guid.Parse("10000000-0000-0000-0000-000000000007");

    public static readonly Guid MonsteraId =
        Guid.Parse("10000000-0000-0000-0000-000000000008");

    private static readonly IReadOnlyList<RoomItemDefinition> Items =
        Array.AsReadOnly(new[]
        {
            RoomItemDefinition.Create(
                BasicDeskId, "Basic Desk", RoomSlot.Desk, 0),

            RoomItemDefinition.Create(
                OakDeskId, "Oak Desk", RoomSlot.Desk, 60),

            RoomItemDefinition.Create(
                BasicChairId, "Basic Chair", RoomSlot.Chair, 0),

            RoomItemDefinition.Create(
                CozyChairId, "Cozy Chair", RoomSlot.Chair, 40),

            RoomItemDefinition.Create(
                SimplePrintId, "Simple Print", RoomSlot.WallArt, 0),

            RoomItemDefinition.Create(
                MoonPrintId, "Moon Print", RoomSlot.WallArt, 30),

            RoomItemDefinition.Create(
                SmallPlantId, "Small Plant", RoomSlot.Plant, 0),

            RoomItemDefinition.Create(
                MonsteraId, "Monstera", RoomSlot.Plant, 25)
        });

    public IReadOnlyList<RoomItemDefinition> GetAll()
    {
        return Items;
    }

    public RoomItemDefinition GetById(Guid itemId)
    {
        return Items.FirstOrDefault(item => item.Id == itemId)
            ?? throw new KeyNotFoundException(
                $"Room item '{itemId}' was not found.");
    }

    public IReadOnlyList<RoomItemDefinition> GetStarterItems()
    {
        return Items
            .Where(item => item.Price == 0)
            .ToList()
            .AsReadOnly();
    }
}
