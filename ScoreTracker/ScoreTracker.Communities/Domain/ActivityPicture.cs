using ScoreTracker.Communities.Contracts;

namespace ScoreTracker.Communities.Domain;

internal sealed record ActivityPicture(
    DateTimeOffset AsOf,
    ILookup<Guid, CountedSession> Sessions,
    IReadOnlyDictionary<Guid, CountedPlayersRecord> Communities,
    CountedPlayersRecord NotSet)
{
    public const int DaysShown = 28;

    public DateOnly Today { get; } = DateOnly.FromDateTime(AsOf.UtcDateTime);

    public DateTimeOffset AWeekAgo => AsOf.AddDays(-7);

    public DateOnly FirstDayShown => Today.AddDays(1 - DaysShown);

    public DateTimeOffset? LastPlayedBy(IEnumerable<CommunityPerson> people)
    {
        return people.SelectMany(person => Sessions[person.UserId])
            .Where(session => session.Day >= FirstDayShown)
            .Max(session => (DateTimeOffset?)session.At);
    }

    public PumbilityRise RiseInAWeek(Guid userId)
    {
        return Sessions[userId].Where(session => session.At > AWeekAgo)
            .Aggregate(PumbilityRise.None, (sum, session) => sum.And(session.Rise));
    }
}

internal sealed record CountedSession(
    Guid UserId,
    IReadOnlyList<Guid> StoredSessionIds,
    DateTimeOffset At,
    bool IsFirst,
    int Upscores,
    IReadOnlyList<double> Sums,
    PumbilityRise Rise)
{
    public DateOnly Day { get; } = DateOnly.FromDateTime(At.UtcDateTime);
}

internal readonly record struct PumbilityRise(double Total, double Singles, double Doubles)
{
    public static readonly PumbilityRise None = new(0, 0, 0);

    public PumbilityRise And(PumbilityRise other)
    {
        return new PumbilityRise(Total + other.Total, Singles + other.Singles, Doubles + other.Doubles);
    }
}
