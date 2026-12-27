namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class PumbilityHabit
{
    private const int AddedBeforeDividing = 2;
    private const double HalfTheUsual = .5;
    private const double WellAboveTheUsual = 1.3;
    private const double TimesItsSquareRoot = 2;
    private const double SmallestUsual = .5;

    private static readonly int[] LastOfEachStretch = [25, 50, 100, 150, 250, 400, 700, int.MaxValue];

    private readonly double[] _onOneOfItsCharts = new double[LastOfEachStretch.Length];
    private readonly double[] _wasted = new double[LastOfEachStretch.Length];

    public PumbilityHabit(IEnumerable<PoolStretch[]> people)
    {
        var plays = new int[LastOfEachStretch.Length];
        foreach (var pool in people)
            for (var i = 0; i < pool.Length; i++)
            {
                plays[i] += pool[i].Plays;
                _wasted[i] += pool[i].Wasted;
                _onOneOfItsCharts[i] += pool[i].OnOneOfItsCharts;
            }

        for (var i = 0; i < plays.Length; i++)
        {
            _wasted[i] /= Math.Max(1, plays[i]);
            _onOneOfItsCharts[i] /= Math.Max(1, plays[i]);
        }
    }

    public bool IsClearFor(PlayersYear year)
    {
        return IsClear(InStretches(PumbilityPool.PlaysOnceItIsFull(year.Phoenix2)));
    }

    public bool IsClear(PoolStretch[] own)
    {
        var usualWaste = own.Select((stretch, i) => stretch.Plays * _wasted[i]).Sum();
        var usualReturns = own.Select((stretch, i) => stretch.Plays * _onOneOfItsCharts[i]).Sum();
        var returns = own.Sum(stretch => stretch.OnOneOfItsCharts);
        return Against(own.Sum(stretch => stretch.Wasted), usualWaste) <= HalfTheUsual
            && Against(returns, usualReturns) >= WellAboveTheUsual
            && returns - usualReturns >= TimesItsSquareRoot * Math.Sqrt(Math.Max(usualReturns, SmallestUsual));
    }

    public static PoolStretch[] InStretches(IReadOnlyList<PoolPlay> plays)
    {
        var stretches = new PoolStretch[LastOfEachStretch.Length];
        for (var i = 0; i < plays.Count; i++)
        {
            ref var stretch = ref stretches[Array.FindIndex(LastOfEachStretch, last => i <= last)];
            stretch = new PoolStretch(stretch.Plays + 1, stretch.Wasted + (plays[i].CouldRaiseIt ? 0 : 1),
                stretch.OnOneOfItsCharts + (plays[i].IsOnOneOfItsCharts ? 1 : 0));
        }

        return stretches;
    }

    private static double Against(int own, double usual)
    {
        return (own + AddedBeforeDividing) / (usual + AddedBeforeDividing);
    }
}

internal readonly record struct PoolStretch(int Plays, int Wasted, int OnOneOfItsCharts);
