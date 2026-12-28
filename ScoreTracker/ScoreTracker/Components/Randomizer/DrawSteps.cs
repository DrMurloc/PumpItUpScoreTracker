namespace ScoreTracker.Web.Components.Randomizer;

public sealed class DrawSteps
{
    public const string Writing = "write";
    public const int MostSteps = 60;
    public const int MostDraws = 4;

    private static readonly TimeSpan InOneGo = TimeSpan.FromSeconds(1.5);

    private readonly List<LyingDraw> _ahead = [];
    private readonly Dictionary<int, LyingDraw> _draws = [];
    private readonly List<LyingDraw> _past = [];

    private int _deals;
    private string _series = "";
    private DateTimeOffset _since;

    public int NextDeal()
    {
        return ++_deals;
    }

    public void Remember(LyingDraw now, DateTimeOffset at, string series = "")
    {
        var goesOn = series != "" && series == _series && (series.StartsWith(Writing) || at - _since < InOneGo);
        (_series, _since) = (series, at);
        _ahead.Clear();
        if (!goesOn) Push(now);
    }

    public void RememberTheDraw(LyingDraw now)
    {
        _series = "";
        _ahead.Clear();
        var last = now.IsSettled ? -1 : _past.FindLastIndex(step => step.IsSettled);
        if (last < 0) Push(now);
        else _past.RemoveRange(last + 1, _past.Count - last - 1);
    }

    public bool CanGoBack(LyingDraw now)
    {
        return _past.Any(step => !step.LiesAs(now));
    }

    public LyingDraw? GoBack(LyingDraw now)
    {
        _series = "";
        while (_past.Count > 0)
        {
            var step = _past[^1];
            _past.RemoveAt(_past.Count - 1);
            if (step.LiesAs(now)) continue;
            _ahead.Add(now);
            return step;
        }

        return null;
    }

    public LyingDraw? GoForward(LyingDraw now)
    {
        if (_ahead.Count == 0) return null;
        var step = _ahead[^1];
        _ahead.RemoveAt(_ahead.Count - 1);
        _past.Add(now);
        return step;
    }

    public void Note(LyingDraw now)
    {
        _draws[now.Deal] = Finished(now);
        foreach (var old in _draws.Keys.Where(deal => deal != now.Deal).OrderDescending().Skip(MostDraws).ToArray())
            _draws.Remove(old);
    }

    public IReadOnlyList<LyingDraw> Earlier(LyingDraw now)
    {
        return _draws.Values.Where(draw => draw.Deal != now.Deal).OrderByDescending(draw => draw.Deal).Take(MostDraws)
            .ToArray();
    }

    public void Forget()
    {
        _series = "";
        _past.Clear();
        _ahead.Clear();
        _draws.Clear();
    }

    private void Push(LyingDraw now)
    {
        _past.Add(Finished(now));
        if (_past.Count > MostSteps) _past.RemoveAt(0);
    }

    private static LyingDraw Finished(LyingDraw draw)
    {
        return draw.Unfinished.Aggregate(draw, (all, bucket) => all.Writing(bucket, null));
    }
}
