using LittleHours.Domain.Aggregates.Focus;

namespace LittleHours.Application.Contracts.Focus;

public interface IFocusSessionRepository
{
    Task<FocusSession?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<FocusSession?> GetLatestActiveAsync(
        CancellationToken cancellationToken = default);

    Task AddAsync(
        FocusSession session,
        CancellationToken cancellationToken = default);

    Task SaveAsync(
        FocusSession session,
        CancellationToken cancellationToken = default);
}
