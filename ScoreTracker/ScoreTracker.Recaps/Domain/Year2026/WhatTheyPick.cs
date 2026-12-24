using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class WhatTheyPick
{
    private const int PlaysToJudge = 50;
    private const int FewestSessionsWithACoOp = 3;
    private const int SessionsToJudge = 3;
    private const int ChartsOfAFolderSession = 6;
    private const int ChartsOfABuffet = 4;
    private const int ChartsToJudge = 30;
    private const int LowestHardmodeLevel = 14;
    private const int FewestWeeks = 4;
    private const int DailyStepsInstead = 5;
    private const int PlaysOfAnArtist = 15;
    private const int SongsOfAnArtist = 3;
    private const int SessionsOfAnArtist = 5;

    private static readonly DateTimeOffset HardmodeOpened = new(2026, 9, 15, 13, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly FirstWeek = new(2026, 7, 20);

    public static Measure? NewSongs(PlayersYear year)
    {
        return ShareOfDatedPlays(year, play => year.Crowd.Charts.OfNewSongs.Contains(play.Chart.Id));
    }

    public static Measure? SongsFromBeforeFiesta(PlayersYear year)
    {
        return ShareOfDatedPlays(year, play => year.Crowd.Charts.FromBeforeFiesta.Contains(play.Chart.Id));
    }

    public static Measure? TitleCharts(PlayersYear year)
    {
        return ShareOfDatedPlays(year, play => year.Crowd.Charts.ThatCarryATitle.Contains(play.Chart.Id));
    }

    public static Measure? KPop(PlayersYear year)
    {
        return ShareOfDatedPlays(year, play => play.Chart.Song.Channel == Channel.KPop);
    }

    public static Measure? ShortCuts(PlayersYear year)
    {
        return ShareOfDatedPlays(year, play => play.Chart.Song.Type == SongType.ShortCut);
    }

    public static Measure? LongSongs(PlayersYear year)
    {
        return ShareOfDatedPlays(year, play => play.Chart.Song.Type is SongType.FullSong or SongType.Remix);
    }

    public static Measure? Singles(PlayersYear year)
    {
        return ShareOfSinglesAndDoubles(year, ChartType.Single);
    }

    public static Measure? Doubles(PlayersYear year)
    {
        return ShareOfSinglesAndDoubles(year, ChartType.Double);
    }

    public static Measure? CoOps(PlayersYear year)
    {
        var plays = year.Phoenix2.Plays.Where(play => !play.IsWalkOff).ToArray();
        var coOps = plays.Where(play => play.Chart.Type == ChartType.CoOp).ToArray();
        var sessions = year.Phoenix2.Sessions.Count(session => session.Any(play => play.Chart.Type == ChartType.CoOp))
                       + coOps.Where(play => !play.HasADate).Select(play => play.At.UtcDateTime.Date).Distinct().Count();
        return plays.Length >= PlaysToJudge
            ? new Measure(coOps.Length / (double)plays.Length, sessions >= FewestSessionsWithACoOp)
            : null;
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

    public static Measure? PlaysThatCouldHaveCounted(PlayersYear year)
    {
        return PumbilityPool.CouldBeRaisedOnceItIsFull(year.Phoenix2) is { Count: >= PlaysToJudge } plays
            ? new Measure(plays.Count(could => could) / (double)plays.Count)
            : null;
    }

    public static Measure? PlaysThatCouldNotHaveCounted(PlayersYear year)
    {
        return PumbilityPool.CouldBeRaisedOnceItIsFull(year.Phoenix2) is { Count: >= PlaysToJudge } plays
            ? new Measure(plays.Count(could => !could) / (double)plays.Count)
            : null;
    }

    public static Measure? ChartsTheWorldPlaysLeast(PlayersYear year)
    {
        var charts = year.Phoenix2.DatedPlays
            .Where(play => play.Chart.IsASingleOrDouble() && !year.Crowd.Charts.OfNewSongs.Contains(play.Chart.Id))
            .Select(play => play.Chart.Id).Distinct().ToArray();
        return year.HasFiftyPlays && charts.Length >= ChartsToJudge
            ? new Measure(charts.Count(year.Crowd.Charts.PlayedLeast.Contains) / (double)charts.Length,
                !year.Holds(Badge2026.EasyModeIsRightThere))
            : null;
    }

    public static Measure? HardmodeCharts(PlayersYear year)
    {
        var charts = year.Phoenix2.Plays
            .Where(play => play.At >= HardmodeOpened && !play.IsWalkOff && play.Chart.IsASingleOrDouble()
                           && play.Chart.Level >= LowestHardmodeLevel)
            .Select(play => play.Chart.Id).Distinct().ToArray();
        return year.HasFiftyPlays && charts.Length >= ChartsToJudge
            ? new Measure(charts.Count(year.Crowd.Charts.Hardmode.Contains) / (double)charts.Length,
                year.Player.ShowsHardmode)
            : null;
    }

    public static Measure? WeeksOnTheWeeklyCharts(PlayersYear year)
    {
        if (!year.HasFiftyPlays) return null;

        var boards = year.Crowd.Charts.OnTheWeeklyBoards;
        var lastWeek = boards.Select(board => board.Week).DefaultIfEmpty(DateOnly.MinValue).Max();
        var plays = year.Phoenix2.DatedPlays
            .Select(play => (play.IsWalkOff, On: new WeeklyBoardChart(PlayWeek.Of(PlayDay.Of(play.At)), play.Chart.Id)))
            .Where(play => play.On.Week >= FirstWeek && play.On.Week <= lastWeek).ToArray();
        var hasDailySteps = year.Player.DailySteps.Select(entry => entry.Day)
            .Where(day => day < PlayDay.Of(RecapEditions.Year2026.Until)).Distinct().Count() >= DailyStepsInstead;
        if (plays.Length == 0) return hasDailySteps ? new Measure(0, IsEarnedAnotherWay: true) : null;

        var weeks = plays.Where(play => !play.IsWalkOff && boards.Contains(play.On)).Select(play => play.On.Week)
            .Distinct().Count();
        var allWeeks = (lastWeek.DayNumber - plays.Min(play => play.On.Week).DayNumber) / 7 + 1;
        return new Measure(weeks / (double)allWeeks, weeks >= FewestWeeks, hasDailySteps);
    }

    public static Measure? TimesTheUsualShareOfOneArtist(PlayersYear year)
    {
        var charts = ChartsOfEachSession(year.Phoenix2).ToArray();
        if (!year.HasFiftyPlays || charts.Length == 0) return null;

        return new Measure(charts
            .SelectMany(chart => year.Crowd.Charts.ArtistsOf(chart.Chart.Song)
                .Select(artist => (Artist: artist, chart.Chart.Song.Name, chart.Session)))
            .GroupBy(play => play.Artist)
            .Where(artist => artist.Count() >= PlaysOfAnArtist
                             && artist.Select(play => play.Name).Distinct().Count() >= SongsOfAnArtist
                             && artist.Select(play => play.Session).Distinct().Count() >= SessionsOfAnArtist)
            .Select(artist => artist.Count() / (double)charts.Length / year.Crowd.ShareOf(artist.Key))
            .DefaultIfEmpty(0).Max());
    }

    public static IEnumerable<(Chart Chart, int Session)> ChartsOfEachSession(PlayerOnMix player)
    {
        return player.Sessions.SelectMany((session, i) =>
            session.Select(play => play.Chart).DistinctBy(chart => chart.Id).Select(chart => (chart, i)));
    }

    private static Measure? ShareOfDatedPlays(PlayersYear year, Func<RecapPlay, bool> counts)
    {
        var plays = year.Phoenix2.DatedPlays;
        return plays.Count >= PlaysToJudge ? new Measure(plays.Count(counts) / (double)plays.Count) : null;
    }

    private static Measure? ShareOfSinglesAndDoubles(PlayersYear year, ChartType type)
    {
        var plays = year.Phoenix2.Plays.Where(play => !play.IsWalkOff && play.Chart.IsASingleOrDouble()).ToArray();
        return plays.Length >= PlaysToJudge
            ? new Measure(plays.Count(play => play.Chart.Type == type) / (double)plays.Length)
            : null;
    }

    private static IEnumerable<IReadOnlyList<Chart>> SinglesAndDoublesOfEachSession(PlayerOnMix player)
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
