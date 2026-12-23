using System.Threading;
using System.Threading.Tasks;
using LittleHours.Domain.Aggregates.Companion;

namespace LittleHours.Application.Contracts.Companion;

public interface ICompanionProfileRepository
{
    Task<CompanionProfile?> GetAsync(
        CancellationToken cancellationToken = default);

    Task SaveAsync(
        CompanionProfile profile,
        CancellationToken cancellationToken = default);
}
