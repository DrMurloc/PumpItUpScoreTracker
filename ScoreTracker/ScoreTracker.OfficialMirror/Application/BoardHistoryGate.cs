namespace ScoreTracker.OfficialMirror.Application;

internal static class BoardHistoryGate
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public static async Task OneAtATime(Func<Task> work, CancellationToken cancellationToken)
    {
        await Gate.WaitAsync(cancellationToken);
        try
        {
            await work();
        }
        finally
        {
            Gate.Release();
        }
    }
}
