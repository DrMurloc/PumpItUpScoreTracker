using System.Diagnostics;

namespace ScoreTracker.Data.Persistence;

public static class SmallPieces
{
    public static async Task<T> ThenRest<T>(Func<Task<T>> piece, CancellationToken cancellationToken = default)
    {
        var started = Stopwatch.GetTimestamp();
        var result = await piece();
        await Task.Delay(Stopwatch.GetElapsedTime(started), cancellationToken);
        return result;
    }
}
