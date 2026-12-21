using System;
using System.Threading;
using System.Threading.Tasks;

namespace LittleHours.Application.Contracts.Focus;

public interface IFocusCompletionTransaction
{
    Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);
}
