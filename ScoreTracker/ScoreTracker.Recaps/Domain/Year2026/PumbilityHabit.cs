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

    public PumbilityHabit(IEnumerable<IReadOnlyList<PoolPlay>> people)
    {
        var plays = new int[LastOfEachStretch.Length];
        foreach (var play in people.SelectMany(InStretches))
        {
            plays[play.Stretch]++;
            if (!play.Play.CouldRaiseIt) _wasted[play.Stretch]++;
            if (play.Play.IsOnOneOfItsCharts) _onOneOfItsCharts[play.Stretch]++;
        }

        for (var i = 0; i < plays.Length; i++)
        {
            _wasted[i] /= Math.Max(1, plays[i]);
            _onOneOfItsCharts[i] /= Math.Max(1, plays[i]);
        }
    }

    public bool IsClearFor(PlayersYear year)
    {
        return IsClear(PumbilityPool.PlaysOnceItIsFull(year.Phoenix2));
    }

    public bool IsClear(IReadOnlyList<PoolPlay> own)
    {
        var plays = InStretches(own).ToArray();
        var usualWaste = plays.Sum(play => _wasted[play.Stretch]);
        var usualReturns = plays.Sum(play => _onOneOfItsCharts[play.Stretch]);
        var returns = plays.Count(play => play.Play.IsOnOneOfItsCharts);
        return Against(plays.Count(play => !play.Play.CouldRaiseIt), usualWaste) <= HalfTheUsual
            && Against(returns, usualReturns) >= WellAboveTheUsual
            && returns - usualReturns >= TimesItsSquareRoot * Math.Sqrt(Math.Max(usualReturns, SmallestUsual));
    }

    private static double Against(int own, double usual)
    {
        return (own + AddedBeforeDividing) / (usual + AddedBeforeDividing);
    }

    private static IEnumerable<(PoolPlay Play, int Stretch)> InStretches(IReadOnlyList<PoolPlay> plays)
    {
        return plays.Select((play, i) => (play, Array.FindIndex(LastOfEachStretch, last => i <= last)));
    }
}
