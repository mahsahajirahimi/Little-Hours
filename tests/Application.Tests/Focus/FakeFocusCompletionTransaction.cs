using System;
using System.Threading;
using System.Threading.Tasks;
using LittleHours.Application.Contracts.Focus;

namespace LittleHours.Application.Tests.Focus;

internal sealed class FakeFocusCompletionTransaction
    : IFocusCompletionTransaction
{
    public Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        return operation(cancellationToken);
    }
}
