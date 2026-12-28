namespace ScoreTracker.Web.Components.CommunityTools.Wires;

public sealed class Turns
{
    private readonly SemaphoreSlim _turn = new(1);
    private Task _readBefore = Task.CompletedTask;
    private int _saves;

    public Task SaveAsync(Func<Task> save) => TakeAsync(async () =>
    {
        try
        {
            await save();
        }
        finally
        {
            _saves++;
        }
    });

    public async Task ReadAsync<T>(Func<Task<T>> ask, Action<T> takeIn)
    {
        var (before, isRead) = (_readBefore, new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
        _readBefore = isRead.Task;
        try
        {
            await ReadUntilUpToDateAsync(ask, takeIn);
            await before;
        }
        finally
        {
            isRead.SetResult();
        }
    }

    private async Task ReadUntilUpToDateAsync<T>(Func<Task<T>> ask, Action<T> takeIn)
    {
        for (var isUpToDate = false; !isUpToDate;)
        {
            var saves = _saves;
            var answer = await ask();
            await TakeAsync(() =>
            {
                isUpToDate = saves == _saves;
                if (isUpToDate) takeIn(answer);
                return Task.CompletedTask;
            });
        }
    }

    private async Task TakeAsync(Func<Task> work)
    {
        await _turn.WaitAsync();
        try
        {
            await work();
        }
        finally
        {
            _turn.Release();
        }
    }
}
