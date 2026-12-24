using LittleHours.Application.Contracts.Room;
using LittleHours.Application.DTOs.Room;
using LittleHours.Domain.Aggregates.Room;
using LittleHours.Domain.Enums.Room;

namespace LittleHours.Application.UseCases.Room;

public sealed class RoomProfileManagementUseCase
{
    private readonly IRoomProfileRepository _repository;
    private readonly RoomItemCatalog _catalog;

    public RoomProfileManagementUseCase(
        IRoomProfileRepository repository,
        RoomItemCatalog catalog)
    {
        _repository = repository;
        _catalog = catalog;
    }

    public async Task<RoomProfileDto> GetOrCreateAsync(
        CancellationToken cancellationToken = default)
    {
        var (profile, isNew) =
            await LoadOrCreateAsync(cancellationToken);

        if (isNew)
        {
            await _repository.SaveAsync(
                profile, cancellationToken);
        }

        return ToDto(profile);
    }

    public async Task<RoomProfileDto> EquipAsync(
        Guid itemId,
        CancellationToken cancellationToken = default)
    {
        _catalog.GetById(itemId);

        var (profile, isNew) =
            await LoadOrCreateAsync(cancellationToken);

        var changed = profile.Equip(itemId);

        if (isNew || changed)
        {
            await _repository.SaveAsync(
                profile, cancellationToken);
        }

        return ToDto(profile);
    }

    public async Task<RoomProfileDto> UnequipAsync(
        RoomSlot slot,
        CancellationToken cancellationToken = default)
    {
        var (profile, isNew) =
            await LoadOrCreateAsync(cancellationToken);

        var changed = profile.Unequip(slot);

        if (isNew || changed)
        {
            await _repository.SaveAsync(
                profile, cancellationToken);
        }

        return ToDto(profile);
    }

    private async Task<(RoomProfile Profile, bool IsNew)>
        LoadOrCreateAsync(CancellationToken cancellationToken)
    {
        var profile = await _repository.GetAsync(cancellationToken);

        if (profile is not null)
        {
            return (profile, false);
        }

        profile = RoomProfile.Create();

        foreach (var item in _catalog.GetStarterItems())
        {
            profile.Unlock(item);
            profile.Equip(item.Id);
        }

        return (profile, true);
    }

    private RoomProfileDto ToDto(RoomProfile profile)
    {
        var inventory = profile.Items.ToDictionary(
            item => item.ItemId);

        var items = _catalog.GetAll()
            .Select(definition =>
            {
                var isOwned = inventory.TryGetValue(
                    definition.Id, out var item);

                return new RoomItemDto(
                    definition.Id,
                    definition.Name,
                    definition.Slot,
                    definition.Price,
                    isOwned,
                    item?.IsEquipped ?? false);
            })
            .ToList()
            .AsReadOnly();

        return new RoomProfileDto(profile.Id, items);
    }
}
