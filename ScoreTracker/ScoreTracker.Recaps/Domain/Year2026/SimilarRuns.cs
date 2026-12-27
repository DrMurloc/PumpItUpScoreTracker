namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class SimilarRuns(IEnumerable<(Guid Person, FinishedRun Run)> finishedRuns)
{
    private readonly (int Level, (Guid Person, bool IsAPass, Place Place)[] Runs)[] _byLevel = finishedRuns
        .GroupBy(run => run.Run.Level, run => (run.Person, run.Run.IsAPass, Place.Of(run.Run)))
        .Select(level => (level.Key, level.ToArray())).ToArray();

    public int? PassesAmongTheNearest(int count, FinishedRun run, Guid leavingOut)
    {
        var from = Place.Of(run);
        var nearest = new PriorityQueue<bool, double>(count);
        foreach (var (level, runs) in _byLevel.OrderBy(level => Math.Abs(level.Level - run.Level)))
        {
            if (nearest.Count == count && IsTooFar(level - run.Level, nearest)) break;

            foreach (ref readonly var other in runs.AsSpan())
            {
                if (other.Person == leavingOut) continue;

                var distance = other.Place.DistanceFrom(from);
                if (nearest.Count < count) nearest.Enqueue(other.IsAPass, -distance);
                else nearest.EnqueueDequeue(other.IsAPass, -distance);
            }
        }

        return nearest.Count == count ? nearest.UnorderedItems.Count(other => other.Element) : null;
    }

    private static bool IsTooFar(int levels, PriorityQueue<bool, double> nearest)
    {
        return nearest.TryPeek(out _, out var farthest) && levels * levels > -farthest;
    }

    private readonly record struct Place(double Level, double Notes, double Misses, double Bads)
    {
        private const double NotesThatWeighALevel = .15;
        private const double MissesThatWeighALevel = .15;
        private const double BadsThatWeighALevel = .35;

        public static Place Of(FinishedRun run)
        {
            double notes = run.Notes;
            return new Place(run.Level, Math.Log(notes) / NotesThatWeighALevel,
                Math.Log((run.Misses + 1) / notes) / MissesThatWeighALevel, Math.Log((run.Bads + 3) / notes) / BadsThatWeighALevel);
        }

        public double DistanceFrom(in Place other)
        {
            return Square(Level - other.Level) + Square(Notes - other.Notes) + Square(Misses - other.Misses)
                   + Square(Bads - other.Bads);
        }

        private static double Square(double value)
        {
            return value * value;
        }
    }
}
