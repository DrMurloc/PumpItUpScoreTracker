using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed class SessionPlays
{
    public static readonly SessionPlays None = new([]);

    private readonly IReadOnlyList<SessionPlay> _all;

    private SessionPlays(IReadOnlyList<SessionPlay> all) => _all = all;

    public IEnumerable<PlayKind> Kinds => Enum.GetValues<PlayKind>().Where(kind => kind == PlayKind.All || _all.Any(play => play.Is(kind)));

    public IReadOnlyList<SessionPlay> Of(PlayKind kind) => _all.Where(play => play.Is(kind)).ToArray();

    public static SessionPlays Of(PlayerSkyline skyline, SkylineSession session, IReadOnlyCollection<ScoreHighlightRecord> highlights, IReadOnlyDictionary<Guid, int> phoenixBests)
    {
        var earned = highlights.ToLookup(highlight => highlight.ChartId);
        var places = skyline.Folders.Values.SelectMany(folder => folder.Passes.Select((pass, at) => (pass.Chart.Id, pass.Session, Place: at + 1))).Where(pass => pass.Session == session.At).ToDictionary(pass => pass.Id, pass => pass.Place);
        var plays = session.Told.Group.Rows.Where(play => skyline.Charts.ContainsKey(play.ChartId)).GroupBy(play => play.ChartId)
            .SelectMany(onOneChart => WithTheirPast(skyline, session, skyline.Charts[onOneChart.Key], onOneChart.OrderBy(play => play.OccurredAt).ToArray(), earned[onOneChart.Key]))
            .Select(play => play with { OverPhoenix = OverPhoenix(play, phoenixBests), PlaceInFolder = play.Is(PlayKind.NewPasses) && places.TryGetValue(play.Chart.Id, out var place) ? place : null });
        return new SessionPlays(plays.OrderByDescending(play => (int)play.Chart.Level).ThenBy(play => play.Chart.Id).ThenByDescending(play => play.Play.OccurredAt)
            .Select((play, at) => play with { At = at }).ToArray());
    }

    private static IEnumerable<SessionPlay> WithTheirPast(PlayerSkyline skyline, SkylineSession session, Chart chart, IReadOnlyList<RecentSessionsPage.ScoreEventRecord> plays, IEnumerable<ScoreHighlightRecord> earned)
    {
        var everyPlay = skyline.PlaysOn(chart).OrderBy(kept => kept.Play.OccurredAt).ToArray();
        var tries = skyline.TriesToPass(chart).Count;
        var pinned = Pinned(plays, earned);
        for (var at = 0; at < plays.Count; at++)
        {
            var play = plays[at];
            var earlier = everyPlay.TakeWhile(kept => kept.Play.OccurredAt < play.OccurredAt).ToArray();
            var firstPass = earlier.FirstOrDefault(kept => !kept.Play.IsBroken);
            var isTheSameEvening = earlier.Length > 0 && earlier[0].At == session.At && session.Evenings.Any(evening => evening.Holds(earlier[0].Play.OccurredAt) && evening.Holds(play.OccurredAt));
            yield return new SessionPlay(0, play, chart)
            {
                Flags = pinned[at].Flags, Detail = pinned[at].Detail,
                HasEarlierPlays = earlier.Length > 0, TriesToPass = tries, WasPlayedInAnEarlierSession = earlier.Any(kept => kept.At != session.At),
                FirstTriedOn = earlier.Length > 0 && !isTheSameEvening ? SessionDays.DayOf(earlier[0].Play.OccurredAt) : null,
                FirstPassedOn = firstPass != null && firstPass.At != session.At ? SessionDays.DayOf(firstPass.Play.OccurredAt) : null,
                WasPassedEarlierInTheSession = firstPass?.At == session.At,
                BestSoFar = earlier.Where(kept => !kept.Play.IsBroken).Select(kept => kept.Play.Score).Append(play.PreviousBest).Max()
            };
        }
    }

    private static (HighlightFlags Flags, HighlightDetail? Detail)[] Pinned(IReadOnlyList<RecentSessionsPage.ScoreEventRecord> plays, IEnumerable<ScoreHighlightRecord> earned)
    {
        var pinned = new (HighlightFlags Flags, HighlightDetail? Detail)[plays.Count];
        var earners = Enumerable.Range(0, plays.Count).Where(at => plays[at].Classification is ScoreEventClassification.NewPass or ScoreEventClassification.Upscore).ToArray();
        if (earners.Length == 0) return pinned;

        foreach (var (highlight, fromTheEnd) in earned.OrderByDescending(highlight => highlight.OccurredAt).Select((highlight, at) => (highlight, at)).Reverse())
        {
            var at = earners[^(fromTheEnd < earners.Length ? fromTheEnd + 1 : 1)];
            pinned[at] = (pinned[at].Flags | highlight.Flags, Richer(pinned[at].Detail, highlight.Detail));
        }

        return pinned;
    }

    private static HighlightDetail? Richer(HighlightDetail? older, HighlightDetail? newer) => FactsIn(newer) >= FactsIn(older) ? newer : older;

    private static int FactsIn(HighlightDetail? detail) => detail == null ? 0
        : new object?[] { detail.PumbilityRank, detail.FolderDebutOrdinal, detail.PeerCount, detail.PeerPercentile, detail.AttemptsBeforeClear, detail.OfficialPlace }.Count(fact => fact != null);

    private static int? OverPhoenix(SessionPlay play, IReadOnlyDictionary<Guid, int> phoenixBests) =>
        !play.IsBroken && play.Play.Score is { } score && phoenixBests.TryGetValue(play.Chart.Id, out var best) && score > best && !(play.Play.PreviousBest >= best) ? score - best : null;
}
