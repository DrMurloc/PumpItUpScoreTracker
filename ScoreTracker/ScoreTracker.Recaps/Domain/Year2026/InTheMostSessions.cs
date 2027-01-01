using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class InTheMostSessions
{
    public static IReadOnlyList<(Name Song, int Sessions)> Songs(PlayerOnMix player)
    {
        return Of<Name>(player, chart => [chart.Song.WithoutItsCut()], song => song.ToString());
    }

    public static IReadOnlyList<(Chart Chart, int Sessions)> Charts(PlayerOnMix player)
    {
        var charts = player.DatedPlays.Select(play => play.Chart).DistinctBy(chart => chart.Id).ToDictionary(chart => chart.Id);
        return Of<Guid>(player, chart => [chart.Id], id => charts[id].FullName())
            .Select(chart => (charts[chart.What], chart.Sessions)).ToArray();
    }

    public static IReadOnlyList<(Name Credit, int Sessions)> Credits(PlayerOnMix player, Func<Chart, Name?> creditOf)
    {
        return Of<Name>(player, chart => creditOf(chart) is { } credit && credit != Artists.NoCredit ? [credit] : [],
            credit => credit.ToString());
    }

    public static IReadOnlyList<(Name Artist, int Sessions)> Makers(PlayerOnMix player, Func<Chart, IReadOnlyList<Name>> artistsOf)
    {
        return Of(player, artistsOf, artist => artist.ToString());
    }

    private static IReadOnlyList<(T What, int Sessions)> Of<T>(PlayerOnMix player, Func<Chart, IReadOnlyList<T>> of, Func<T, string> nameOf)
        where T : notnull
    {
        return player.Sessions.SelectMany(session => session.SelectMany(play => of(play.Chart)).Distinct())
            .CountBy(what => what).Select(what => (What: what.Key, Sessions: what.Value))
            .OrderByDescending(what => what.Sessions).ThenBy(what => nameOf(what.What), StringComparer.Ordinal).ToArray();
    }
}
