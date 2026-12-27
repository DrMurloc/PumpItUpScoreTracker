using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class ArtistsPlayed
{
    public static IEnumerable<ArtistPlayed> OfSongs(PlayersYear year)
    {
        return Of(year, chart => year.Crowd.Charts.ArtistsOf(chart.Song), year.Crowd.ShareOfSongsBy);
    }

    public static IEnumerable<ArtistPlayed> OfSongsByTheirShareAlone(PlayersYear year)
    {
        return Of(year, chart => year.Crowd.Charts.ArtistsOf(chart.Song), _ => 1);
    }

    public static IEnumerable<ArtistPlayed> OfSteps(PlayersYear year)
    {
        return Of(year, year.Crowd.Charts.StepArtistsOf, year.Crowd.ShareOfStepsBy);
    }

    private static IEnumerable<ArtistPlayed> Of(PlayersYear year, Func<Chart, IReadOnlyList<Name>> artistsOf,
        Func<Name, double> everybodysShare)
    {
        var charts = WhatTheyPick.ChartsOfEachSession(year.Phoenix2).ToArray();
        return charts.SelectMany(chart => artistsOf(chart.Chart).Select(artist => (Artist: artist, chart.Chart, chart.Session)))
            .GroupBy(chart => chart.Artist).Where(artist => everybodysShare(artist.Key) > 0)
            .Select(artist => new ArtistPlayed(artist.Key, artist.Count(),
                artist.Select(chart => chart.Chart.Song.Name).Distinct().Count(),
                artist.Select(chart => chart.Session).Distinct().Count(),
                artist.Count() / (double)charts.Length / everybodysShare(artist.Key)));
    }

    public static ArtistPlayed? FurthestAboveEverybody(this IEnumerable<ArtistPlayed> artists)
    {
        return artists.OrderByDescending(artist => artist.TimesTheUsual)
            .ThenBy(artist => artist.Artist.ToString(), StringComparer.Ordinal)
            .Select(artist => (ArtistPlayed?)artist).FirstOrDefault();
    }
}

internal readonly record struct ArtistPlayed(Name Artist, int Charts, int Songs, int Sessions, double TimesTheUsual);
