using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ScoreTracker.Tests.Integration.Fixtures;

[ExcludeFromCodeCoverage]
internal sealed class HeldRead : DbCommandInterceptor
{
    private readonly TaskCompletionSource _begun = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _letGo = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Begun => _begun.Task.WaitAsync(TimeSpan.FromSeconds(30));

    public void LetGo() => _letGo.TrySetResult();

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        _begun.TrySetResult();
        await _letGo.Task.WaitAsync(cancellationToken);
        return result;
    }
}
