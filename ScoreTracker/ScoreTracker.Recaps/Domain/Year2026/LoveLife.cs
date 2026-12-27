using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class LoveLife
{
    private const int SessionsToTell = 4;
    private const int PartsToTell = 2;
    private const double TheLatest = .35;

    private static readonly IReadOnlyList<(PartInYourLife Part, Func<SongInSessions, bool> Plays, Func<SongInSessions, int> Most)> Parts =
        new (PartInYourLife, Func<SongInSessions, bool>, Func<SongInSessions, int>)[]
        {
            (PartInYourLife.ItsComplicated, song => song is { Plays: >= 5, Sessions: >= 2 } && song.Passes * 5 <= song.Plays * 2,
                song => song.Plays),
            (PartInYourLife.TheEx, song => song.Sessions >= 3 && song.SessionsSince >= Math.Max(4, song.Of * TheLatest),
                song => song.Sessions),
            (PartInYourLife.NewCrush, song => song.Sessions >= 2 && song.First > song.Of * (1 - TheLatest) && song.SessionsSince <= 2,
                song => song.Sessions),
            (PartInYourLife.TheFling, song => song is { Sessions: 1, Plays: >= 3, SessionsSince: >= 3 }, song => song.Plays)
        };

    public static IReadOnlyList<(PartInYourLife Part, SongInSessions Song)> Of(PlayersYear year, Told told)
    {
        var sessions = year.Phoenix2.Sessions;
        if (sessions.Count < SessionsToTell) return [];

        var songs = sessions.SelectMany((session, i) => session.Select(play => (Play: play, Session: i + 1)))
            .Where(play => !told.Has(play.Play.Chart.Song)).GroupBy(play => play.Play.Chart.Song.WithoutItsCut())
            .Select(song => new SongInSessions(song.Key, song.Count(), song.Count(play => !play.Play.IsBroken),
                song.Select(play => play.Session).Distinct().Count(), song.First().Session, song.Last().Session,
                sessions.Count)
            {
                FirstDay = year.Clock.DayOf(song.First().Play.At), LastDay = year.Clock.DayOf(song.Last().Play.At)
            })
            .OrderBy(song => song.Name.ToString(), StringComparer.Ordinal).ToArray();
        var life = new List<(PartInYourLife Part, SongInSessions Song)>();
        foreach (var (part, plays, most) in Parts)
            if (songs.Where(song => plays(song) && life.All(taken => taken.Song.Name != song.Name)).MaxBy(most) is { } song)
                life.Add((part, song));
        return life.Count >= PartsToTell ? life : [];
    }
}

internal sealed record SongInSessions(Name Name, int Plays, int Passes, int Sessions, int First, int Last, int Of)
{
    public DateOnly FirstDay { get; init; }

    public DateOnly LastDay { get; init; }

    public int SessionsSince => Of - Last;
}
