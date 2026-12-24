using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class OtherPeoplesRuns
{
    private const int RunsALevelCountsAs = 4;

    private readonly Dictionary<Kind, Total> _everybodys = new();
    private readonly Dictionary<(Guid Person, Kind Kind), Total> _own = new();

    public OtherPeoplesRuns(IEnumerable<(Guid Person, RecapPlay Run)> runs, Func<RecapPlay, double[]> numbersOf)
    {
        foreach (var (person, run) in runs)
        {
            var numbers = numbersOf(run);
            foreach (var kind in new[] { Kind.OnItsChart(run), Kind.AtItsLevel(run) })
            {
                TotalOf(_everybodys, kind, numbers.Length).Add(numbers);
                TotalOf(_own, (person, kind), numbers.Length).Add(numbers);
            }
        }
    }

    public double[]? AverageLike(RecapPlay run, Guid leavingOut)
    {
        if (Others(Kind.AtItsLevel(run), leavingOut) is not { } level) return null;

        var chart = Others(Kind.OnItsChart(run), leavingOut);
        return level.Sums.Select((sum, i) => ((chart?.Sums[i] ?? 0) + RunsALevelCountsAs * sum / level.Runs)
                                             / ((chart?.Runs ?? 0) + RunsALevelCountsAs)).ToArray();
    }

    private Total? Others(Kind kind, Guid leavingOut)
    {
        if (!_everybodys.TryGetValue(kind, out var others)) return null;
        if (_own.TryGetValue((leavingOut, kind), out var own)) others = others.Without(own);
        return others.Runs == 0 ? null : others;
    }

    private static Total TotalOf<TKey>(Dictionary<TKey, Total> totals, TKey key, int numbers) where TKey : notnull
    {
        if (!totals.TryGetValue(key, out var total)) totals[key] = total = Total.Of(numbers);
        return total;
    }

    private readonly record struct Kind(Guid? ChartId, ChartType Type, int Level, bool IsCutShort)
    {
        public static Kind OnItsChart(RecapPlay run)
        {
            return AtItsLevel(run) with { ChartId = run.Chart.Id };
        }

        public static Kind AtItsLevel(RecapPlay run)
        {
            return new Kind(null, run.Chart.Type, run.Chart.Level, run.IsStageBroken);
        }
    }

    private sealed class Total(double[] sums, int runs)
    {
        public double[] Sums { get; } = sums;

        public int Runs { get; private set; } = runs;

        public static Total Of(int numbers)
        {
            return new Total(new double[numbers], 0);
        }

        public void Add(double[] numbers)
        {
            for (var i = 0; i < numbers.Length; i++) Sums[i] += numbers[i];
            Runs++;
        }

        public Total Without(Total own)
        {
            return new Total(Sums.Select((sum, i) => sum - own.Sums[i]).ToArray(), Runs - own.Runs);
        }
    }
}
