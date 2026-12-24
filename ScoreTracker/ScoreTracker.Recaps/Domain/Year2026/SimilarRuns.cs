namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class SimilarRuns
{
    private const int RunsOfALeaf = 16;

    private readonly Branch? _all;
    private readonly (Guid Person, bool IsAPass, Place Place)[] _runs;

    public SimilarRuns(IEnumerable<(Guid Person, RecapPlay Run)> finishedRuns)
    {
        _runs = finishedRuns.Select(run => (run.Person, IsAPass: !run.Run.IsBroken, Place: Place.Of(run.Run)))
            .OrderBy(run => run.Place).ThenBy(run => run.IsAPass).ToArray();
        _all = _runs.Length == 0 ? null : BranchOf(0, _runs.Length);
    }

    public int? PassesAmongTheNearest(int count, RecapPlay run, Guid leavingOut)
    {
        var nearest = new PriorityQueue<bool, double>(count);
        if (_all != null) Look(_all, Place.Of(run), leavingOut, count, nearest);
        return nearest.Count == count ? nearest.UnorderedItems.Count(other => other.Element) : null;
    }

    private void Look(Branch branch, in Place from, Guid leavingOut, int count, PriorityQueue<bool, double> nearest)
    {
        if (branch.OnlyPerson == leavingOut || IsTooFar(branch.DistanceFrom(from), count, nearest)) return;

        if (branch.Halves is var (one, other))
        {
            var isOneNearer = one.DistanceFrom(from) <= other.DistanceFrom(from);
            Look(isOneNearer ? one : other, from, leavingOut, count, nearest);
            Look(isOneNearer ? other : one, from, leavingOut, count, nearest);
            return;
        }

        foreach (ref readonly var run in _runs.AsSpan(branch.From, branch.Until - branch.From))
        {
            if (run.Person == leavingOut) continue;

            var distance = run.Place.DistanceFrom(from);
            if (nearest.Count < count) nearest.Enqueue(run.IsAPass, -distance);
            else nearest.EnqueueDequeue(run.IsAPass, -distance);
        }
    }

    private static bool IsTooFar(double distance, int count, PriorityQueue<bool, double> nearest)
    {
        return nearest.Count == count && nearest.TryPeek(out _, out var farthest) && distance >= -farthest;
    }

    private Branch BranchOf(int from, int until)
    {
        var runs = _runs.AsSpan(from, until - from);
        var (lowest, highest) = (runs[0].Place, runs[0].Place);
        foreach (ref readonly var run in runs)
            (lowest, highest) = (lowest.LowestWith(run.Place), highest.HighestWith(run.Place));

        if (runs.Length <= RunsOfALeaf)
            return new Branch(from, until, lowest, highest, OnlyPersonOf(runs), null);

        runs.Sort(Place.AlongTheWidest(lowest, highest));
        var middle = (from + until) / 2;
        var (one, other) = (BranchOf(from, middle), BranchOf(middle, until));
        return new Branch(from, until, lowest, highest, one.OnlyPerson == other.OnlyPerson ? one.OnlyPerson : null,
            (one, other));
    }

    private static Guid? OnlyPersonOf(ReadOnlySpan<(Guid Person, bool IsAPass, Place Place)> runs)
    {
        foreach (ref readonly var run in runs)
            if (run.Person != runs[0].Person)
                return null;
        return runs[0].Person;
    }

    private sealed record Branch(int From, int Until, Place Lowest, Place Highest, Guid? OnlyPerson,
        (Branch One, Branch Other)? Halves)
    {
        public double DistanceFrom(in Place place)
        {
            return place.DistanceFromBetween(Lowest, Highest);
        }
    }

    private readonly record struct Place(double Level, double Notes, double Misses, double Bads) : IComparable<Place>
    {
        private const double NotesThatWeighALevel = .15;
        private const double MissesThatWeighALevel = .15;
        private const double BadsThatWeighALevel = .35;

        public static Place Of(RecapPlay run)
        {
            var judged = run.Judgements!;
            double notes = judged.NoteCount;
            return new Place(run.Chart.Level, Math.Log(notes) / NotesThatWeighALevel,
                Math.Log((judged.Misses + 1) / notes) / MissesThatWeighALevel,
                Math.Log((judged.Bads + 3) / notes) / BadsThatWeighALevel);
        }

        public int CompareTo(Place other)
        {
            return (Level, Notes, Misses, Bads).CompareTo((other.Level, other.Notes, other.Misses, other.Bads));
        }

        public double DistanceFrom(in Place other)
        {
            return Square(Level - other.Level) + Square(Notes - other.Notes) + Square(Misses - other.Misses)
                   + Square(Bads - other.Bads);
        }

        public double DistanceFromBetween(in Place lowest, in Place highest)
        {
            return Square(Outside(Level, lowest.Level, highest.Level))
                   + Square(Outside(Notes, lowest.Notes, highest.Notes))
                   + Square(Outside(Misses, lowest.Misses, highest.Misses))
                   + Square(Outside(Bads, lowest.Bads, highest.Bads));
        }

        public Place LowestWith(in Place other)
        {
            return new Place(Math.Min(Level, other.Level), Math.Min(Notes, other.Notes),
                Math.Min(Misses, other.Misses), Math.Min(Bads, other.Bads));
        }

        public Place HighestWith(in Place other)
        {
            return new Place(Math.Max(Level, other.Level), Math.Max(Notes, other.Notes),
                Math.Max(Misses, other.Misses), Math.Max(Bads, other.Bads));
        }

        public static Comparison<(Guid Person, bool IsAPass, Place Place)> AlongTheWidest(Place lowest, Place highest)
        {
            var measures = new Func<Place, double>[]
                { place => place.Level, place => place.Notes, place => place.Misses, place => place.Bads };
            var widest = measures.MaxBy(measure => measure(highest) - measure(lowest))!;
            return (run, other) => widest(run.Place).CompareTo(widest(other.Place));
        }

        private static double Outside(double value, double lowest, double highest)
        {
            return Math.Max(0, Math.Max(lowest - value, value - highest));
        }

        private static double Square(double value)
        {
            return value * value;
        }
    }
}
