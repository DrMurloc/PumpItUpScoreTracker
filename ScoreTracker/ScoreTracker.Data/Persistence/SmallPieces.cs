using System.Diagnostics;

namespace ScoreTracker.Data.Persistence;

public static class SmallPieces
{
    public static async Task<T> ThenRest<T>(Func<Task<T>> piece, CancellationToken cancellationToken = default)
    {
        var started = Stopwatch.GetTimestamp();
        var result = await piece();
        await RestSince(started, cancellationToken);
        return result;
    }

    public static Task RestSince(long started, CancellationToken cancellationToken = default)
    {
        return Task.Delay(Stopwatch.GetElapsedTime(started), cancellationToken);
    }
}
