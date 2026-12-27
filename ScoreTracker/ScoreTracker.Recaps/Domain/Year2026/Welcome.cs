using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class Welcome
{
    private const int WeeksDrawn = 6;
    private const int GoodPlace = 60;
    private const int ChartsNamed = 4;
    private const int TitlesToTell = 5;
    private const int PlaysOfALongerStart = 20;

    public static HelloSlide Hello(TheirYear year, WhatHappened what)
    {
        return new HelloSlide(year.Year.Player.SeenBefore + 1, TheStart.IsOnAKeyboard(year, what));
    }

    public static NameGotHereFirstSlide? NameGotHereFirst(TheirYear year)
    {
        var player = year.Year.Player;
        var before = player.WeeksOnWorldBoards.Where(week => player.Imports.Count > 0 && week.CompletedAt < player.Imports.Min())
            .OrderBy(week => week.CompletedAt).ToArray();
        if (before.Length == 0) return null;

        var slide = new NameGotHereFirstSlide(before.TakeLast(WeeksDrawn)
            .Select(week => new WeekOnTheBoards(DateOnly.FromDateTime(week.CompletedAt.UtcDateTime), week.Boards)).ToArray());
        var bestThen = before.Min(week => week.BestPlace);
        var inTheWorld = WorldPlaces.BestOf(player.WorldPlaces.GetValueOrDefault(MixEnum.Phoenix2) ?? [], year.Year.Crowd.Charts.All);
        return inTheWorld?.Place <= bestThen
            ? WithTheBestPlace(slide, inTheWorld.Place, inTheWorld.ChartId)
            : WithTheBestPlace(slide, bestThen, null);
    }

    public static BroughtSlide? Brought(TheirYear year)
    {
        var slide = WhatTheyBrought(year);
        return slide is { PassedCharts: 0, Plays: null, ChartsOnRise: null, Titles: null } ? null : slide;
    }

    private static BroughtSlide WhatTheyBrought(TheirYear year)
    {
        if (year.IsOnPhoenix2) return OnPhoenix2(year);

        return year.IsOnRiseAlone
            ? new BroughtSlide(MixEnum.Rise, year.ChartsOnRise)
            {
                ChartsByName = ByName(year.OnAKeyboard), PerfectGames = ToTell(OnRise.PerfectGamesOf(year))
            }
            : new BroughtSlide(MixEnum.Phoenix, year.PassedOnPhoenix)
            {
                ChartsOnRise = ToTell(year.ChartsOnRise), Titles = TitlesToldOf(year, year.Year.Player.TitlesOnPhoenix)
            };
    }

    private static BroughtSlide OnPhoenix2(TheirYear year)
    {
        var plays = year.Phoenix2.Plays;
        return new BroughtSlide(MixEnum.Phoenix2, year.Phoenix2.PassedCharts.Count)
        {
            Plays = ToTell(plays.Count),
            Since = year.Phoenix2.DatedPlays.FirstOrDefault() is { } first ? year.Clock.DayOf(first.At) : null,
            IsUndefeated = plays.Count is > 0 and < PlaysOfALongerStart && plays.All(play => !play.IsBroken),
            ChartsByName = ByName([year.Phoenix2]),
            ChartsOnRise = ToTell(year.ChartsOnRise),
            Titles = TitlesToldOf(year, year.Year.Player.Titles.Count)
        };
    }

    private static int? TitlesToldOf(TheirYear year, int titles)
    {
        return year.ChartsOnRise == 0 ? ToTell(titles, TitlesToTell) : null;
    }

    private static IReadOnlyList<ScoreOnAMix> ByName(IReadOnlyList<PlayerOnMix> games)
    {
        var passed = games.SelectMany(game => game.PassedCharts.Values.Select(chart => (game.Mix, Passed: chart)))
            .GroupBy(chart => chart.Passed.Chart.Id).Select(chart => chart.MaxBy(best => best.Passed.BestScore)).ToArray();
        if (passed.Length > ChartsNamed || passed.Any(chart => chart.Passed.BestScore == null)) return [];

        var played = games.SelectMany(game => game.Plays).Where(play => !play.IsBroken).OrderBy(play => play.At)
            .Select(play => play.Chart.Id).Distinct().ToList();
        return passed.OrderBy(chart => played.IndexOf(chart.Passed.Chart.Id)).ThenBy(chart => chart.Passed.Chart.FullName(), StringComparer.Ordinal)
            .Select(chart => new ScoreOnAMix(chart.Mix, chart.Passed.Chart.Id, chart.Passed.BestScore!.Value)).ToArray();
    }

    private static NameGotHereFirstSlide WithTheBestPlace(NameGotHereFirstSlide slide, int place, Guid? chartId)
    {
        return place <= GoodPlace ? slide with { BestPlace = place, ChartOfTheBestPlace = chartId } : slide;
    }

    private static int? ToTell(int count, int fromOn = 1)
    {
        return count >= fromOn ? count : null;
    }
}
