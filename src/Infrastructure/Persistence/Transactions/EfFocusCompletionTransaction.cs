using System;
using System.Threading;
using System.Threading.Tasks;
using LittleHours.Application.Contracts.Focus;
using Microsoft.EntityFrameworkCore;

namespace LittleHours.Infrastructure.Persistence.Transactions;

public sealed class EfFocusCompletionTransaction
    : IFocusCompletionTransaction
{
    private readonly FocusDbContext _dbContext;

    public EfFocusCompletionTransaction(FocusDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        if (_dbContext.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "The database context has unsaved changes.");
        }

        _dbContext.ChangeTracker.Clear();

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            var result = await operation(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return result;
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(
                    CancellationToken.None);
            }
            finally
            {
                _dbContext.ChangeTracker.Clear();
            }

            throw;
        }
    }
}
