using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class BehindTheDoors
{
    private const int SessionsOfComingBack = 2;
    private const int OtherSongs = 4;
    private const int ChartsOfTheUsual = 5;
    private const int ArtistsInARow = 5;
    private const int OldScoresBeaten = 4;
    private const int OldScoresStanding = 3;
    private const int SongsOfAFloor = 6;
    private const int SongsOfAnArtist = 3;
    private const int ScoresToBeProudOf = 5;

    public static ScoreOnAChart? TheHardestOfTheOtherType(PlayerOnMix player, ChartType type)
    {
        return player.PassedCharts.Values
            .Where(passed => passed.Chart.IsASingleOrDouble() && passed.Chart.Type != type && passed.BestScore != null)
            .OrderByDescending(passed => (int)passed.Chart.Level).ThenByDescending(passed => passed.BestScore)
            .ThenBy(passed => passed.Chart.FullName(), StringComparer.Ordinal)
            .Select(passed => new ScoreOnAChart(passed.Chart.Id, passed.BestScore!.Value)).FirstOrDefault();
    }

    public static IReadOnlyList<ChartInSessions> SongsTheyCameBackTo(IEnumerable<(Name Song, int Sessions)> songs, Name butNot,
        ChartsOfTheYear charts)
    {
        return songs.Where(song => song.Song != butNot && song.Sessions >= SessionsOfComingBack).Take(OtherSongs)
            .Select(song => new ChartInSessions(charts.AChartOf(song.Song).Id, song.Sessions)).ToArray();
    }

    public static IReadOnlyList<ChartInSessions> TheUsual(PlayerOnMix player)
    {
        return InTheMostSessions.Charts(player).Where(chart => chart.Sessions >= SessionsOfComingBack).Take(ChartsOfTheUsual)
            .Select(chart => new ChartInSessions(chart.Chart.Id, chart.Sessions)).ToArray();
    }

    public static IReadOnlyList<SongOfAMonth> TheSongOfEachMonth(PlayersYear year)
    {
        return year.Phoenix2.DatedPlays.Select(play => (Play: play, Day: year.Clock.DayOf(play.At)))
            .Where(play => play.Day.Year == RecapEditions.Year2026.From.Year)
            .GroupBy(play => play.Day.Month, play => play.Play).OrderBy(month => month.Key)
            .Select(month => new SongOfAMonth(month.Key, year.Crowd.Charts.AChartOf(month.CountBy(play => play.Chart.Song.WithoutItsCut())
                .OrderByDescending(song => song.Value).ThenBy(song => song.Key.ToString(), StringComparer.Ordinal).First().Key).Id))
            .ToArray();
    }

    public static IReadOnlyList<ArtistInSessions> TheFirstArtistsWith(Name named, PlayerOnMix player,
        Func<Chart, IReadOnlyList<Name>> artistsOf, Func<Chart, Name?> creditOf)
    {
        var artists = InTheMostSessions.Makers(player, artistsOf);
        var theNamed = artists.Any(artist => artist.Artist == named) ? named : WhoIsCreditedAs(named, player, artistsOf, creditOf);
        var sessions = theNamed == null
            ? InTheMostSessions.Credits(player, creditOf).First(credit => credit.Credit == named).Sessions
            : artists.First(artist => artist.Artist == theNamed).Sessions;
        return artists.Take(ArtistsInARow).Where(artist => artist.Artist != theNamed)
            .Select(artist => new ArtistInSessions(artist.Artist.ToString(), artist.Sessions))
            .Append(new ArtistInSessions(named.ToString(), sessions)).OrderByDescending(artist => artist.Sessions)
            .ThenBy(artist => artist.Artist, StringComparer.Ordinal).ToArray();
    }

    private static Name? WhoIsCreditedAs(Name credit, PlayerOnMix player, Func<Chart, IReadOnlyList<Name>> artistsOf,
        Func<Chart, Name?> creditOf)
    {
        var credited = player.DatedPlays.Select(play => play.Chart).First(chart => creditOf(chart) == credit);
        return artistsOf(credited) is [var one] ? (Name?)one : null;
    }

    public static IReadOnlyList<ThenAndNow> BeatenByTheMost(IEnumerable<Rematch> rematches)
    {
        return ThenAndNow(rematches.OrderByDescending(rematch => rematch.PointsGained), OldScoresBeaten);
    }

    public static IReadOnlyList<ThenAndNow> StillStanding(IEnumerable<Rematch> rematches)
    {
        return ThenAndNow(rematches.Where(rematch => rematch.PointsGained < 0).OrderBy(rematch => rematch.PointsGained),
            OldScoresStanding);
    }

    public static MoreDoor.DancePartner With(this MoreDoor.DancePartner door, PlayersYear year)
    {
        var songs = year.Crowd.Together.SongsWithEachOther(year.Person, year.Phoenix2.DatedPlays)[door.PersonId].ToArray();
        var onTheSameChart = songs.SelectMany(play => year.Crowd.Together.OthersAtTheSameMoment(year.Person, play)
            .Where(other => other.Person == door.PersonId && other.Finish.ChartId == play.Chart.Id).Take(1)
            .Select(other => (Own: play.Score, Theirs: other.Finish.Score))).ToArray();
        return door with
        {
            ChartsOfTheSongs = songs.DistinctBy(play => play.Chart.Song.Name).Take(SongsOfAFloor).Select(play => play.Chart.Id).ToArray(),
            OnTheSameChart = onTheSameChart.Length,
            WonByYou = onTheSameChart.Count(scores => scores.Own > scores.Theirs),
            WonByThem = onTheSameChart.Count(scores => scores.Own < scores.Theirs)
        };
    }

    public static IReadOnlyList<ChartInSessions> SongsBy(Name artist, PlayersYear year)
    {
        return InTheMostSessions.Songs(year.Phoenix2)
            .Select(song => (Chart: year.Crowd.Charts.AChartOf(song.Song), song.Sessions))
            .Where(song => year.Crowd.Charts.ArtistsOf(song.Chart.Song).Contains(artist)).Take(SongsOfAnArtist)
            .Select(song => new ChartInSessions(song.Chart.Id, song.Sessions)).ToArray();
    }

    public static IReadOnlyList<Guid> PassedOnXxToo(RecapPlayer player, params IReadOnlyList<PlayerOnMix> mixes)
    {
        return player.Scores.OlderMixes.Where(record => record is { Mix: MixEnum.XX, IsBroken: false })
            .Select(record => record.ChartId).Distinct().Where(chart => mixes.All(mix => mix.PassedCharts.ContainsKey(chart))).ToArray();
    }

    public static IReadOnlyList<ThenAndNow> TheBestOf(IEnumerable<Guid> charts, PlayerOnMix? then, PlayerOnMix now)
    {
        return charts.Select(chart => (Then: then?.PassedCharts[chart].BestScore, Now: now.PassedCharts[chart]))
            .OrderByDescending(chart => chart.Now.BestScore).ThenByDescending(chart => (int)chart.Now.Chart.Level)
            .ThenBy(chart => chart.Now.Chart.FullName(), StringComparer.Ordinal).Take(ScoresToBeProudOf)
            .Select(chart => new ThenAndNow(chart.Now.Chart.Id, chart.Then, chart.Now.BestScore)).ToArray();
    }

    private static IReadOnlyList<ThenAndNow> ThenAndNow(IOrderedEnumerable<Rematch> rematches, int atMost)
    {
        return rematches.ThenBy(rematch => rematch.Chart.FullName(), StringComparer.Ordinal).Take(atMost)
            .Select(rematch => new ThenAndNow(rematch.Chart.Id, rematch.Before, rematch.Now)).ToArray();
    }
}
