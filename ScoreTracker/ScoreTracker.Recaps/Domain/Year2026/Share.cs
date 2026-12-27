namespace ScoreTracker.Recaps.Domain.Year2026;

internal readonly record struct Share(int Part, int All)
{
    public double Value => All == 0 ? 0 : Part / (double)All;

    public Share TheRest => new(All - Part, All);

    public int InPercent => All == 0 ? 0 : (int)((200L * Part + All) / (2L * All));

    public int InWholePercent => All == 0 ? 0 : (int)(100L * Part / All);

    public static Share Of<T>(IReadOnlyCollection<T> all, Func<T, bool> counts)
    {
        return new Share(all.Count(counts), all.Count);
    }

    public Measure? From(int least, bool hasTheRest = true)
    {
        return All >= least ? new Measure(Value, hasTheRest) : null;
    }

    public override string ToString()
    {
        return $"{Part} of {All}";
    }
}
