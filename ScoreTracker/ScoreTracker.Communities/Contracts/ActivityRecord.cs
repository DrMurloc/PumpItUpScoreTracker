namespace ScoreTracker.Communities.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ActivityRecord(ActivityMoment LastSevenDays, IReadOnlyList<ActivityMoment> Days);

[ExcludeFromCodeCoverage]
public sealed record ActivityMoment(IReadOnlyList<ActivityCount> Counts)
{
    public ActivityCount this[ActivityStat stat] => Counts[(int)stat];
}

[ExcludeFromCodeCoverage]
public sealed record ActivityCount(double Sum, int Bright, int Lit);
