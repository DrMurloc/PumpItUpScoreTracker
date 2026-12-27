using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class YearOnPhoenix
{
    private const int MoreThanAnybodyPassesInADay = 50;

    private static readonly DateOnly TheAutumnBefore = new(2025, 10, 1);

    private readonly RatedOnPhoenix _ratings;

    public YearOnPhoenix(PlayersYear year, PlayerOnMix phoenix)
    {
        _ratings = year.Player.PhoenixRatings;
        var before = year.Player.Scores.PassedOnPhoenixBefore;
        var charts = phoenix.Plays.Where(play => !play.IsBroken).GroupBy(pass => pass.Chart.Id)
            .Select(passes => (passes.First().Chart, Best: passes.Max(pass => pass.Score))).ToArray();
        var onRecordBefore = charts.Count(chart => before.ContainsKey(chart.Chart.Id));
        var firstPasses = Math.Min(charts.Length - onRecordBefore, _ratings.PassesGained);
        OldCharts = new Share(charts.Length - firstPasses, charts.Length);
        BeatenScores = OldCharts.Part - onRecordBefore
            + charts.Count(chart => before.TryGetValue(chart.Chart.Id, out var old) && chart.Best > old);
        var passedBefore = before.Keys.Where(phoenix.PassedCharts.ContainsKey).Select(chart => phoenix.PassedCharts[chart].Chart)
            .Where(chart => chart.IsASingleOrDouble()).ToArray();
        HigherThanBefore = HigherLevel.Between(passedBefore, charts.Select(chart => chart.Chart))
            .OrderByDescending(higher => higher.To).ThenBy(higher => higher.Type).FirstOrDefault();
        IsTheirHardestOfAll = HigherThanBefore is { } higher && passedBefore.All(chart => chart.Level <= higher.From);

        var since = phoenix.DatedPlays.Where(play => play.At >= TheYear.Phoenix2Opened).ToArray();
        SincePhoenix2 = since.Length > 0 ? new PlaysSince(since.Length, year.Clock.DaysOf(since).Count) : null;
        DaysWithAScore = year.Clock.DaysOf(phoenix.Plays);

        var ofACollection = CanTellThisYearFromBefore ? new HashSet<DateOnly>() : DaysACollectionCameIn(phoenix, year.Clock);
        PlaysOfThisYear = phoenix.Plays.Where(play => play.HasADate || !ofACollection.Contains(year.Clock.DayOf(play.At))).ToArray();
    }

    public Share OldCharts { get; }

    public int BeatenScores { get; }

    public HigherLevel? HigherThanBefore { get; }

    public bool IsTheirHardestOfAll { get; }

    public PlaysSince? SincePhoenix2 { get; }

    public IReadOnlyList<DateOnly> DaysWithAScore { get; }

    public IReadOnlyList<RecapPlay> PlaysOfThisYear { get; }

    public bool CanTellThisYearFromBefore => _ratings.LastBeforeTheTime?.Day >= TheAutumnBefore;

    public double LevelsGained => _ratings is { LastBeforeTheTime: { } before, LastInIt: { } now }
        ? now.CompetitiveLevel - before.CompetitiveLevel
        : 0;

    private static HashSet<DateOnly> DaysACollectionCameIn(PlayerOnMix phoenix, OwnClock clock)
    {
        var days = phoenix.Plays.Where(play => !play.HasADate).CountBy(play => clock.DayOf(play.At)).OrderBy(day => day.Key).ToArray();
        return days.Where((day, i) => i == 0 || day.Value > MoreThanAnybodyPassesInADay * (day.Key.DayNumber - days[i - 1].Key.DayNumber))
            .Select(day => day.Key).ToHashSet();
    }
}
