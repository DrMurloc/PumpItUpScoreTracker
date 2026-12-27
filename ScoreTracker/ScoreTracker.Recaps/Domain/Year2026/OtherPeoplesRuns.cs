using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class OtherPeoplesRuns
{
    private const int RunsALevelCountsAs = 4;

    private readonly IReadOnlyDictionary<Kind, Total> _everybodys;
    private readonly Func<JudgedRun, double[]> _numbersOf;
    private readonly IReadOnlyDictionary<Guid, JudgedRun[]> _runs;

    public OtherPeoplesRuns(IReadOnlyDictionary<Guid, JudgedRun[]> runs, Func<JudgedRun, double[]> numbersOf)
    {
        (_runs, _numbersOf) = (runs, numbersOf);
        _everybodys = TotalsOf(runs.Values.SelectMany(own => own));
    }

    public Func<JudgedRun, double[]?> AverageLeavingOut(Guid person)
    {
        var own = TotalsOf(_runs.GetValueOrDefault(person) ?? []);
        return run =>
        {
            if (Others(Kind.AtItsLevel(run)) is not { } level) return null;

            var chart = Others(Kind.OnItsChart(run));
            return level.Sums.Select((sum, i) => ((chart?.Sums[i] ?? 0) + RunsALevelCountsAs * sum / level.Runs)
                                                 / ((chart?.Runs ?? 0) + RunsALevelCountsAs)).ToArray();
        };

        Total? Others(Kind kind)
        {
            if (!_everybodys.TryGetValue(kind, out var others)) return null;

            if (own.TryGetValue(kind, out var theirs)) others = others.Without(theirs);
            return others.Runs == 0 ? null : others;
        }
    }

    private IReadOnlyDictionary<Kind, Total> TotalsOf(IEnumerable<JudgedRun> runs)
    {
        var totals = new Dictionary<Kind, Total>();
        foreach (var run in runs)
            foreach (var kind in new[] { Kind.OnItsChart(run), Kind.AtItsLevel(run) })
            {
                if (!totals.TryGetValue(kind, out var total)) totals[kind] = total = new Total();
                total.Add(_numbersOf(run));
            }

        return totals;
    }

    private readonly record struct Kind(Guid? ChartId, ChartType Type, int Level, bool IsCutShort)
    {
        public static Kind OnItsChart(JudgedRun run)
        {
            return AtItsLevel(run) with { ChartId = run.ChartId };
        }

        public static Kind AtItsLevel(JudgedRun run)
        {
            return new Kind(null, run.Type, run.Level, run.IsCutShort);
        }
    }

    private sealed class Total
    {
        public double[] Sums { get; private set; } = [];

        public int Runs { get; private set; }

        public void Add(double[] numbers)
        {
            if (Runs++ == 0) Sums = new double[numbers.Length];
            for (var i = 0; i < numbers.Length; i++) Sums[i] += numbers[i];
        }

        public Total Without(Total own)
        {
            return new Total { Sums = Sums.Select((sum, i) => sum - own.Sums[i]).ToArray(), Runs = Runs - own.Runs };
        }
    }
}
