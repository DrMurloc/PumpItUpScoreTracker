using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class TheirYear
{
    private const int TriesKept = 1_000;

    private const int SessionsOfTheStart = 3;
    private const int PassesOfTheStart = 10;

    private static readonly PlayerOnMix NothingOnPhoenix = new(MixEnum.Phoenix, Array.Empty<RecapPlay>(),
        new Dictionary<Guid, PassedChart>());

    public TheirYear(PlayersYear year)
    {
        Year = year;
        Phoenix = year.Player.Scores.Mixes.GetValueOrDefault(MixEnum.Phoenix) ?? NothingOnPhoenix;
        OnPhoenixAlone = new YearOnPhoenix(year, Phoenix);
        PhoenixThisYear = TheStart.IsNew(year.Player) || OnPhoenixAlone.PlaysOfThisYear.Count == Phoenix.Plays.Count
            ? Phoenix
            : new PlayerOnMix(MixEnum.Phoenix, OnPhoenixAlone.PlaysOfThisYear, Phoenix.PassedCharts);
        DaysOnPhoenix2 = Clock.DaysOf(Phoenix2.DatedPlays);
        DaysOnEither = Clock.DaysOf(Phoenix2.DatedPlays.Concat(Phoenix.DatedPlays));
        OldCharts = Share.Of(Phoenix2.PassedCharts.Values.ToArray(), passed => Phoenix.HasPassed(passed.Chart));
        Rematches = RematchesOf(Phoenix, Phoenix2);
        HigherThanOnPhoenix = HigherLevel.Between(Phoenix.PassedCharts.Values.Select(passed => passed.Chart),
                Phoenix2.PassedCharts.Values.Select(passed => passed.Chart))
            .OrderByDescending(higher => higher.Levels).ThenBy(higher => higher.Type).FirstOrDefault();
        Climb = ClimbSince(0);
        MostFailed = MostFailedOf(Phoenix2);
        HoursOfSongs = Phoenix2.Plays.Sum(play => play.Chart.Song.Duration.TotalHours);

        OnAKeyboard = year.Player.Scores.Mixes.Where(mix => MixProfiles.For(mix.Key).Platform == Platform.Keyboard)
            .Select(mix => mix.Value).ToArray();
        ChartsOnRise = OnAKeyboard.SelectMany(mix => mix.PassedCharts.Keys).Distinct().Count();
        FirstOnRise = OnAKeyboard.SelectMany(mix => mix.Plays).Select(play => (DateTimeOffset?)play.At).Min();
    }

    public PlayersYear Year { get; }

    public OwnClock Clock => Year.Clock;

    public PlayerOnMix Phoenix2 => Year.Phoenix2;

    public PlayerOnMix Phoenix { get; }

    public PlayerOnMix PhoenixThisYear { get; }

    public IReadOnlyList<PlayerOnMix> OnAKeyboard { get; }

    public YearOnPhoenix OnPhoenixAlone { get; }

    public IReadOnlyList<DateOnly> DaysOnPhoenix2 { get; }

    public IReadOnlyList<DateOnly> DaysOnEither { get; }

    public Share OldCharts { get; }

    public IReadOnlyList<Rematch> Rematches { get; }

    public HigherLevel? HigherThanOnPhoenix { get; }

    public HigherLevel? Climb { get; }

    public Siege? MostFailed { get; }

    public double HoursOfSongs { get; }

    public int ChartsOnRise { get; }

    public DateTimeOffset? FirstOnRise { get; }

    public int PassedOnPhoenix => Phoenix.PassedCharts.Count;

    public Share RematchesWon => Share.Of(Rematches, rematch => rematch.PointsGained > 0);

    public int SessionsWithAPass => PassesOfEachSession().Count;

    public int DaysAwayFromPhoenix2 => LongestWait(DaysOnPhoenix2);

    public bool IsOnPhoenix2 => ChartsThisYearOn(Phoenix2) > 0;

    public int ChartsOnAPad => ChartsThisYearOn(Phoenix2) + ChartsThisYearOn(PhoenixThisYear);

    public bool IsOnRiseAlone => ChartsOnAPad == 0 && OnAKeyboard.Count > 0;

    public bool HasEverPlayedOnAPad => ChartsOnAPad + Phoenix.PassedCharts.Count
        + Year.Player.Scores.PassedOnPhoenixBefore.Count + Year.Player.Scores.OlderMixes.Count > 0;

    public IEnumerable<RecapPlay> FirstDatedPasses => Phoenix2.DatedPlays.Where(play => !play.IsBroken)
        .DistinctBy(pass => pass.Chart.Id);

    public HigherLevel? ClimbFromAFairStart()
    {
        return ClimbSince(PassesOfTheStart);
    }

    public IReadOnlyList<HardestOfADay> HardestOfEachDay(ChartType type)
    {
        return Phoenix2.DatedPlays.Where(play => !play.IsBroken && play.Chart.Type == type).GroupBy(pass => Clock.DayOf(pass.At))
            .Select(day => new HardestOfADay(day.Key, day.Max(pass => (int)pass.Chart.Level))).ToArray();
    }

    public static int ChartsThisYearOn(PlayerOnMix player)
    {
        return player.Plays.Select(play => play.Chart.Id)
            .Union(player.Mix == MixEnum.Phoenix2 ? player.PassedCharts.Keys : []).Count();
    }

    public static int LongestWait(IReadOnlyList<DateOnly> days)
    {
        return days.Zip(days.Skip(1), (day, next) => next.DayNumber - day.DayNumber).DefaultIfEmpty(0).Max();
    }

    private HigherLevel? ClimbSince(int passesOfTheStart)
    {
        var sessions = PassesOfEachSession();
        var (start, passes) = (0, 0);
        while (start < sessions.Count && (start < SessionsOfTheStart || passes < passesOfTheStart))
            passes += sessions[start++].Count;

        return HigherLevel.Between(sessions.Take(start).SelectMany(session => session).Select(pass => pass.Chart),
                sessions.SelectMany(session => session).Select(pass => pass.Chart))
            .OrderByDescending(higher => higher.Levels).ThenByDescending(higher => higher.Type).FirstOrDefault();
    }

    private IReadOnlyList<IReadOnlyList<RecapPlay>> PassesOfEachSession()
    {
        return Phoenix2.Sessions
            .Select(session => session.Where(play => !play.IsBroken && play.Chart.IsASingleOrDouble()).ToArray())
            .Where(passes => passes.Length > 0).ToArray();
    }

    private static Siege? MostFailedOf(PlayerOnMix player)
    {
        return player.Plays.Where(play => play.IsARealFail && play.Chart.IsASingleOrDouble())
            .GroupBy(play => play.Chart.Id)
            .OrderByDescending(fails => fails.Count()).ThenBy(fails => fails.First().Chart.FullName(), StringComparer.Ordinal)
            .Select(fails => new Siege(fails.First().Chart, fails.Count(), player.Plays
                .Where(play => play.Chart.Id == fails.Key && (!play.IsBroken || play.IsARealFail))
                .Select(play => !play.IsBroken).TakeLast(TriesKept).ToArray())).FirstOrDefault();
    }

    private static IReadOnlyList<Rematch> RematchesOf(PlayerOnMix phoenix, PlayerOnMix phoenix2)
    {
        var bestAt = phoenix2.Plays.Where(play => play is { IsBroken: false, Score: not null }).GroupBy(pass => pass.Chart.Id)
            .ToDictionary(chart => chart.Key, chart => chart.MaxBy(pass => pass.Score)!.At);
        return phoenix2.PassedCharts.Values
            .Select(passed => (passed.Chart, Now: passed.BestScore,
                Before: phoenix.PassedCharts.GetValueOrDefault(passed.Chart.Id).BestScore))
            .Where(chart => chart.Now != null && chart.Before != null && chart.Now != chart.Before)
            .OrderBy(chart => bestAt.GetValueOrDefault(chart.Chart.Id, DateTimeOffset.MaxValue)).ThenBy(chart => chart.Chart.Id)
            .Select(chart => new Rematch(chart.Chart, chart.Before!.Value, chart.Now!.Value)).ToArray();
    }
}

internal sealed record Rematch(Chart Chart, int Before, int Now)
{
    public int PointsGained => Now - Before;
}

internal sealed record Siege(Chart Chart, int Fails, IReadOnlyList<bool> Passes);
