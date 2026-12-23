using System;
using System.Threading;
using System.Threading.Tasks;
using LittleHours.Application.Contracts.Companion;
using LittleHours.Application.DTOs.Companion;
using LittleHours.Domain.Aggregates.Companion;

namespace LittleHours.Application.UseCases.Companion;

public sealed class CompanionProfileManagementUseCase
{
    private const string DefaultName = "Milo";

    private readonly ICompanionProfileRepository _repository;

    public CompanionProfileManagementUseCase(
        ICompanionProfileRepository repository)
    {
        _repository = repository;
    }

    public async Task<CompanionProfileDto> GetOrCreateAsync(
        CancellationToken cancellationToken = default)
    {
        var profile = await _repository.GetAsync(cancellationToken);

        if (profile is null)
        {
            profile = CompanionProfile.Create(DefaultName);

            await _repository.SaveAsync(
                profile,
                cancellationToken);
        }

        return ToDto(profile);
    }

    public async Task<CompanionProfileDto> RenameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        var profile = await _repository.GetAsync(cancellationToken);

        if (profile is null)
        {
            throw new InvalidOperationException(
                "Companion profile has not been initialized.");
        }

        var previousName = profile.Name;

        profile.Rename(name);

        if (profile.Name != previousName)
        {
            await _repository.SaveAsync(
                profile,
                cancellationToken);
        }

        return ToDto(profile);
    }

    private static CompanionProfileDto ToDto(
        CompanionProfile profile)
    {
        return new CompanionProfileDto(
            profile.Id,
            profile.Name.Value);
    }
}
