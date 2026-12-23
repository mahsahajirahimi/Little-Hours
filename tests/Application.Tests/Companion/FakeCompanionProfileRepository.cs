using System.Threading;
using System.Threading.Tasks;
using LittleHours.Application.Contracts.Companion;
using LittleHours.Domain.Aggregates.Companion;

namespace LittleHours.Application.Tests.Companion;

internal sealed class FakeCompanionProfileRepository
    : ICompanionProfileRepository
{
    public CompanionProfile? Profile { get; private set; }

    public int SaveCount { get; private set; }

    public Task<CompanionProfile?> GetAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Profile);
    }

    public Task SaveAsync(
        CompanionProfile profile,
        CancellationToken cancellationToken = default)
    {
        Profile = profile;
        SaveCount++;

        return Task.CompletedTask;
    }
}
