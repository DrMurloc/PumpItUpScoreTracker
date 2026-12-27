using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class TheStart
{
    private const int ImportDaysOfSomebodyNew = 2;
    private const int PassesLeftBehind = 50;
    private const int PlaysSinceTheLastOnPhoenix = 10;

    private static readonly DateTimeOffset NewSince = new(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);

    public static bool IsNew(RecapPlayer player)
    {
        return IsNew(player.FirstSeen, player.Imports);
    }

    public static bool IsNew(DateTimeOffset? firstSeen, IEnumerable<DateTimeOffset> imports)
    {
        return firstSeen >= NewSince
            && DaysWithAnImport(imports.Where(import => import < RecapEditions.Year2026.Until)) <= ImportDaysOfSomebodyNew;
    }

    public static bool HasImportedOnASingleDay(RecapPlayer player)
    {
        return DaysWithAnImport(player.Imports) == 1;
    }

    public static bool IsOnAKeyboard(TheirYear year, WhatHappened what)
    {
        return what is WhatHappened.TheCrossover || year.IsOnRiseAlone;
    }

    public static CoverSlide Cover(TheirYear year, WhatHappened what, RecapEdition edition)
    {
        var scores = year.Year.Player.Scores;
        var charts = scores.Mixes.Select(mix => (Mix: mix.Key,
                Charts: TheirYear.ChartsThisYearOn(mix.Key == MixEnum.Phoenix ? year.PhoenixThisYear : mix.Value)))
            .Concat(scores.OnOlderMixesIn(edition).GroupBy(record => record.Mix)
                .Select(mix => (Mix: mix.Key, Charts: mix.DistinctBy(record => record.ChartId).Count())));
        var games = charts.Where(mix => mix.Charts > 0).OrderByDescending(mix => mix.Charts)
            .ThenByDescending(mix => mix.Mix.DisplayOrder()).Select(mix => mix.Mix).ToArray();
        return new CoverSlide(games.Length > 0 ? games : [MixEnum.Phoenix], IsOnAKeyboard(year, what));
    }

    public static GoodbyeSlide? Goodbye(TheirYear year)
    {
        if (year.Phoenix2.Plays.Count == 0 || year.PassedOnPhoenix < PassesLeftBehind) return null;

        var last = year.Phoenix.DatedPlays.LastOrDefault() is { } inTheYear
            ? (At: inTheYear.At, ChartId: inTheYear.Chart.Id)
            : year.Year.Player.LastDatedPhoenixPlayBefore is { } before
                ? (At: before.OccurredAt, ChartId: before.ChartId)
                : ((DateTimeOffset At, Guid ChartId)?)null;
        if (last is { } goodbye && year.Phoenix2.DatedPlays.Count > 0
            && year.Phoenix2.DatedPlays.Count(play => play.At > goodbye.At) < PlaysSinceTheLastOnPhoenix)
            return null;

        return new GoodbyeSlide(year.PassedOnPhoenix, last is { } song && year.Year.Crowd.Charts.All.ContainsKey(song.ChartId)
            ? new LastSong(year.Clock.DayOf(song.At), song.ChartId)
            : null);
    }

    private static int DaysWithAnImport(IEnumerable<DateTimeOffset> imports)
    {
        return imports.Select(import => import.UtcDateTime.Date).Distinct().Count();
    }
}
