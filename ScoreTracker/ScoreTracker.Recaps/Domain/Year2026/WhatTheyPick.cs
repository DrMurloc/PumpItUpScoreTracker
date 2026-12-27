using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class WhatTheyPick
{
    private const int FewestSessionsWithACoOp = 3;
    private const int SessionsToJudge = 3;
    private const int ChartsOfAFolderSession = 6;
    private const int ChartsOfABuffet = 4;
    private const int LowestHardmodeLevel = 14;
    private const int FewestWeeks = 4;
    private const int DailyStepsInstead = 5;
    private const int PlaysOfAnArtist = 15;
    private const int SongsOfAnArtist = 3;
    private const int SessionsOfAnArtist = 5;

    private static readonly DateTimeOffset HardmodeOpened = new(2026, 9, 15, 13, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly FirstWeek = new(2026, 7, 20);

    public static Share NewSongs(PlayersYear year)
    {
        return ShareOfDatedPlays(year, play => year.Crowd.Charts.OfNewSongs.Contains(play.Chart.Id));
    }

    public static Share SongsFromBeforeFiesta(PlayersYear year)
    {
        return ShareOfDatedPlays(year, play => year.Crowd.Charts.FromBeforeFiesta.Contains(play.Chart.Id));
    }

    public static Share TitleCharts(PlayersYear year)
    {
        return ShareOfDatedPlays(year, play => year.Crowd.Charts.ThatCarryATitle.Contains(play.Chart.Id));
    }

    public static Share KPop(PlayersYear year)
    {
        return ShareOfDatedPlays(year, play => play.Chart.Song.Channel == Channel.KPop);
    }

    public static Share ShortCuts(PlayersYear year)
    {
        return ShareOfDatedPlays(year, play => play.Chart.Song.Type == SongType.ShortCut);
    }

    public static Share LongSongs(PlayersYear year)
    {
        return ShareOfDatedPlays(year, play => play.Chart.Song.Type is SongType.FullSong or SongType.Remix);
    }

    public static Share Singles(PlayersYear year)
    {
        return Share.Of(PlaysToTheEnd(year).Where(play => play.Chart.IsASingleOrDouble()).ToArray(),
            play => play.Chart.Type == ChartType.Single);
    }

    public static Share Doubles(PlayersYear year)
    {
        return Singles(year).TheRest;
    }

    public static Share CoOps(PlayersYear year)
    {
        return Share.Of(PlaysToTheEnd(year).ToArray(), IsACoOp);
    }

    public static bool HasCoOpsInSeveralSessions(PlayersYear year)
    {
        return year.Phoenix2.Sessions.Count(session => session.Any(IsACoOp))
            + PlaysToTheEnd(year).Where(play => IsACoOp(play) && !play.HasADate).Select(play => year.Clock.DayOf(play.At))
                .Distinct().Count() >= FewestSessionsWithACoOp;
    }

    public static Measure? ChartsOfTheSameFolder(PlayersYear year)
    {
        var sessions = SinglesAndDoublesOfEachSession(year.Phoenix2)
            .Where(charts => charts.Count >= ChartsOfAFolderSession).ToArray();
        return year.HasFiftyPlays && sessions.Length >= SessionsToJudge
            ? new Measure(sessions.Sum(charts => charts.Count * OfTheSameFolder(charts))
                          / sessions.Sum(charts => charts.Count))
            : null;
    }

    public static Measure? LevelsApart(PlayersYear year)
    {
        var sessions = SinglesAndDoublesOfEachSession(year.Phoenix2)
            .Select(charts => charts.GroupBy(chart => chart.Type).Where(type => type.Count() >= ChartsOfABuffet)
                .Select(type => type.Select(chart => (int)chart.Level).ToArray()).ToArray())
            .Where(types => types.Length > 0).ToArray();
        var levels = sessions.SelectMany(types => types).ToArray();
        return year.HasFiftyPlays && sessions.Length >= SessionsToJudge
            ? new Measure(levels.Sum(type => type.Length * PairsOf(type).Average(pair => Math.Abs(pair.One - pair.Other)))
                          / levels.Sum(type => type.Length))
            : null;
    }

    public static (Folder Folder, Share Charts)? TheFolderPlayedMost(PlayersYear year)
    {
        return PlaysToTheEnd(year).Select(play => play.Chart).Where(chart => chart.IsASingleOrDouble())
            .DistinctBy(chart => chart.Id).GroupBy(chart => chart.Folder())
            .OrderByDescending(folder => folder.Count()).ThenByDescending(folder => folder.Key.Level)
            .ThenByDescending(folder => folder.Key.Type)
            .Select(folder => ((Folder, Share)?)(folder.Key, new Share(folder.Count(),
                year.Crowd.Charts.ThereByTheEndOfIt.Count(chart => chart.Folder() == folder.Key))))
            .FirstOrDefault();
    }

    public static (ChartType Type, int Lowest, int Highest)? TheWidestSession(PlayersYear year)
    {
        return SinglesAndDoublesOfEachSession(year.Phoenix2)
            .SelectMany(charts => charts.GroupBy(chart => chart.Type).Where(type => type.Count() >= ChartsOfABuffet))
            .Select(type => (type.Key, Lowest: type.Min(chart => (int)chart.Level), Highest: type.Max(chart => (int)chart.Level)))
            .OrderByDescending(type => type.Highest - type.Lowest).ThenByDescending(type => type.Highest)
            .ThenByDescending(type => type.Key)
            .Select(type => ((ChartType, int, int)?)type).FirstOrDefault();
    }

    public static Share PlaysThatCouldHaveCounted(PlayersYear year)
    {
        return Share.Of(PumbilityPool.PlaysOnceItIsFull(year.Phoenix2), play => play.CouldRaiseIt);
    }

    public static Share ChartsTheWorldPlaysLeast(PlayersYear year)
    {
        return Share.Of(year.Phoenix2.DatedPlays
            .Where(play => play.Chart.IsASingleOrDouble() && !year.Crowd.Charts.OfNewSongs.Contains(play.Chart.Id))
            .Select(play => play.Chart.Id).Distinct().ToArray(), year.Crowd.Charts.PlayedLeast.Contains);
    }

    public static Share HardmodeCharts(PlayersYear year)
    {
        return Share.Of(year.Phoenix2.Plays
            .Where(play => play.At >= HardmodeOpened && !play.IsWalkOff && play.Chart.IsASingleOrDouble()
                           && play.Chart.Level >= LowestHardmodeLevel)
            .Select(play => play.Chart.Id).Distinct().ToArray(), year.Crowd.Charts.Hardmode.Contains);
    }

    public static Measure? WeeksOnTheWeeklyCharts(PlayersYear year)
    {
        if (!year.HasFiftyPlays) return null;

        var weeks = WeeksOfTheWeeklyCharts(year);
        var hasDailySteps = year.Player.DailySteps.Select(entry => entry.Day)
            .Where(day => day < PlayDay.Of(RecapEditions.Year2026.Until)).Distinct().Count() >= DailyStepsInstead;
        if (weeks.All == 0) return hasDailySteps ? new Measure(0, IsEarnedAnotherWay: true) : null;

        return new Measure(weeks.Value, weeks.Part >= FewestWeeks, hasDailySteps);
    }

    public static Share WeeksOfTheWeeklyCharts(PlayersYear year)
    {
        var boards = year.Crowd.Charts.OnTheWeeklyBoards;
        var lastWeek = boards.Select(board => board.Week).DefaultIfEmpty(DateOnly.MinValue).Max();
        var plays = year.Phoenix2.DatedPlays
            .Select(play => (play.IsWalkOff, On: new WeeklyBoardChart(PlayWeek.Of(PlayDay.Of(play.At)), play.Chart.Id)))
            .Where(play => play.On.Week >= FirstWeek && play.On.Week <= lastWeek).ToArray();
        return plays.Length == 0
            ? default
            : new Share(plays.Where(play => !play.IsWalkOff && boards.Contains(play.On)).Select(play => play.On.Week)
                    .Distinct().Count(),
                (lastWeek.DayNumber - plays.Min(play => play.On.Week).DayNumber) / 7 + 1);
    }

    public static Measure? TimesTheUsualShareOfOneArtist(OneOfTheCrowd who)
    {
        return who.Year is { HasFiftyPlays: true, DatedPlays: > 0 }
            ? new Measure(who.Year.Favorites.Select(artist => (artist.Share, Usual: who.Crowd.ShareOfSongsBy(artist.Artist)))
                .Where(artist => artist.Usual > 0).Select(artist => artist.Share / artist.Usual).DefaultIfEmpty(0).Max())
            : null;
    }

    public static ArtistPlayed? TheArtistOf(PlayersYear year)
    {
        return ArtistsPlayed.OfSongs(year).Where(IsPlayedALot).FurthestAboveEverybody();
    }

    public static IEnumerable<Favorite> FavoritesOf(PlayersYear year)
    {
        return ArtistsPlayed.OfSongsByTheirShareAlone(year).Where(IsPlayedALot)
            .Select(artist => new Favorite(artist.Artist, artist.TimesTheUsual));
    }

    private static bool IsPlayedALot(ArtistPlayed artist)
    {
        return artist is { Charts: >= PlaysOfAnArtist, Songs: >= SongsOfAnArtist, Sessions: >= SessionsOfAnArtist };
    }

    public static IEnumerable<(Chart Chart, int Session)> ChartsOfEachSession(PlayerOnMix player)
    {
        return player.Sessions.SelectMany((session, i) =>
            session.Select(play => play.Chart).DistinctBy(chart => chart.Id).Select(chart => (chart, i)));
    }

    private static Share ShareOfDatedPlays(PlayersYear year, Func<RecapPlay, bool> counts)
    {
        return Share.Of(year.Phoenix2.DatedPlays, counts);
    }

    private static IEnumerable<RecapPlay> PlaysToTheEnd(PlayersYear year)
    {
        return year.Phoenix2.Plays.Where(play => !play.IsWalkOff);
    }

    private static bool IsACoOp(RecapPlay play)
    {
        return play.Chart.Type == ChartType.CoOp;
    }

    public static IEnumerable<IReadOnlyList<Chart>> SinglesAndDoublesOfEachSession(PlayerOnMix player)
    {
        return player.Sessions.Select(session => session
            .Where(play => !play.IsWalkOff && play.Chart.IsASingleOrDouble())
            .Select(play => play.Chart).DistinctBy(chart => chart.Id).ToArray());
    }

    private static double OfTheSameFolder(IReadOnlyList<Chart> charts)
    {
        return charts.GroupBy(chart => (chart.Type, (int)chart.Level))
            .Sum(folder => folder.Count() * (folder.Count() - 1)) / (double)(charts.Count * (charts.Count - 1));
    }

    private static IEnumerable<(int One, int Other)> PairsOf(IReadOnlyList<int> levels)
    {
        return levels.SelectMany((one, i) => levels.Skip(i + 1).Select(other => (one, other)));
    }
}
