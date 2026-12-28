using ScoreTracker.ScoreLedger.Contracts;

namespace ScoreTracker.Web.Components.SessionsPage;

public enum SumKind
{
    Arrows,
    Perfects,
    Time,
    Plays,
    Days,
    PerfectGames
}

public sealed record SumSoFar(SumKind Kind, long Total, long Added, IReadOnlyList<long> EachSession)
{
    private const int EnoughToCompare = 5;
    private const int TopPlaces = 3;
    private const int SecondsInTenHours = 36_000;

    public long? RoundNumberPassed { get; private init; }

    public int? PlaceAmongSessions { get; private init; }

    public static IReadOnlyList<SumSoFar> UpTo(SkylineSession shown, PlayerSkyline skyline)
    {
        var told = skyline.Sessions.Take(shown.At + 1).ToArray();
        return Enum.GetValues<SumKind>().Select(kind => Of(kind, told)).Where(sum => sum.Total > 0).ToArray();
    }

    private static SumSoFar Of(SumKind kind, IReadOnlyList<SkylineSession> told)
    {
        var (total, added) = (told.Sum(session => In(session.Told.Sums, kind)), In(told[^1].Told.Sums, kind));
        var each = told.Where(session => session.Number != null).Select(session => In(session.Told.Sums, kind)).ToArray();
        var reached = total / RoundEvery(kind) * RoundEvery(kind);
        return new SumSoFar(kind, total, added, each)
        {
            RoundNumberPassed = told.Count > 1 && reached > total - added ? reached : null,
            PlaceAmongSessions = kind != SumKind.Days && added > 0 && each.Length >= EnoughToCompare && each.Count(other => other == added) == 1
                && each.Count(other => other > added) + 1 is var place && place <= TopPlaces ? place : null
        };
    }

    private static long In(SessionHistory.SessionSums sums, SumKind kind) => kind switch
    {
        SumKind.Arrows => sums.Arrows,
        SumKind.Perfects => sums.Perfects,
        SumKind.Time => (long)sums.TimePlayed.TotalSeconds,
        SumKind.Plays => sums.Plays,
        SumKind.Days => sums.NewDays,
        _ => sums.PerfectGames
    };

    private static int RoundEvery(SumKind kind) => kind switch
    {
        SumKind.Arrows or SumKind.Perfects => 250_000,
        SumKind.Time => SecondsInTenHours,
        SumKind.Plays => 500,
        _ => 25
    };
}
