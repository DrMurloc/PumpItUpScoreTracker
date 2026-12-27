namespace ScoreTracker.Components;

internal sealed class Finder<T> : IDisposable
{
    private readonly List<(int Turn, CancellationTokenSource Stop)> _running = [];
    private int _asked;
    private int _shown;

    public string? For { get; private set; }

    public Wanted? Wanted { get; private set; }

    public IReadOnlyList<Found<T>>? Found { get; private set; }

    public Exception? Problem { get; private set; }

    public bool IsLooking => _shown < _asked;

    public async Task<bool> AskAsync(string words, Func<string, CancellationToken, Task<IReadOnlyList<Found<T>>>> find)
    {
        var (turn, stop, wanted) = (++_asked, new CancellationTokenSource(), new Wanted(words));
        _running.Add((turn, stop));
        IReadOnlyList<Found<T>>? found = null;
        Exception? problem = null;
        try
        {
            found = Closest.First(await find(wanted.Text, stop.Token), wanted);
        }
        catch (Exception each)
        {
            problem = each;
        }

        var hasNothingToShow = turn < _asked && found is not { Count: > 0 };
        if (turn <= _shown || hasNothingToShow) return false;
        End(turn);
        (For, Wanted, Found, Problem) = (words, wanted, found, problem);
        return true;
    }

    public void Stop()
    {
        End(++_asked);
        (For, Wanted, Found, Problem) = (null, null, null, null);
    }

    public void Dispose() => Stop();

    private void End(int upTo)
    {
        _shown = upTo;
        foreach (var (_, stop) in _running.Where(each => each.Turn < upTo)) stop.Cancel();
        _running.RemoveAll(each => each.Turn <= upTo);
    }
}
