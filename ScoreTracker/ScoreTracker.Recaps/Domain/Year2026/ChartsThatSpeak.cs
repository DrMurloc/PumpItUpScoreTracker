using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class ChartsThatSpeak
{
    private const int PassesOfAType = 20;
    private const int TheFifthHardest = 4;
    private const int LevelsAboveIt = 3;
    private const int LowestLevelOfTheGame = 27;
    private const int LowestMashedLevel = 24;

    public static Deed? FarAboveTheRest(PlayersYear year)
    {
        return year.Phoenix2.PassedCharts.Values.Where(passed => passed.Chart.IsASingleOrDouble())
            .GroupBy(passed => passed.Chart.Type).Where(type => type.Count() >= PassesOfAType)
            .Select(type => type.OrderByDescending(passed => (int)passed.Chart.Level)
                .ThenByDescending(passed => passed.BestScore).ToArray())
            .Select(type => (Hardest: type[0].Chart, Levels: type[0].Chart.Level - type[TheFifthHardest].Chart.Level))
            .Where(type => type.Levels >= LevelsAboveIt)
            .OrderByDescending(type => type.Levels).ThenByDescending(type => (int)type.Hardest.Level)
            .Select(type => new Deed { Chart = type.Hardest, Number = type.Levels })
            .FirstOrDefault();
    }

    public static Deed? ADoubleOfTheHighestLevels(PlayersYear year)
    {
        return year.Passes.Where(pass => pass.Chart.Type == ChartType.Double && pass.Chart.Level >= LowestLevelOfTheGame)
            .OrderByDescending(pass => (int)pass.Chart.Level)
            .Select(play => Deed.With(year, play))
            .FirstOrDefault();
    }

    public static Deed? ManyHardSinglesAnyWhichWay(PlayersYear year)
    {
        var singles = year.Crowd.Charts.ThereByTheEndOfIt
            .Where(chart => chart.Type == ChartType.Single && chart.Level >= LowestMashedLevel).ToArray();
        var mashed = singles.Count(chart => year.Phoenix2.PassedCharts.GetValueOrDefault(chart.Id).BestScore
                                            < (int)PhoenixLetterGrade.AAA.GetMinimumScoreFor(MixEnum.Phoenix2));
        return mashed * 4 > singles.Length ? new Deed { Number = mashed, Of = singles.Length } : null;
    }

    public static Deed? CleanOnAWallOfBrackets(PlayersYear year)
    {
        return year.Passes.Where(pass => year.Crowd.Charts.BracketWalls.Contains(pass.Chart.Id)
                && pass.Score >= (int)PhoenixLetterGrade.SSSPlus.GetMinimumScoreFor(MixEnum.Phoenix2))
            .OrderByDescending(pass => pass.Score).ThenByDescending(pass => (int)pass.Chart.Level)
            .Select(pass => Deed.With(year, pass) with { Score = pass.Score })
            .FirstOrDefault();
    }

    public static Deed? CanonDForTwo(PlayersYear year)
    {
        return year.Passes.Where(pass => pass.Chart.IsACoOpForTwo() && pass.Chart.Song.Name == "Canon D")
            .Select(play => Deed.With(year, play))
            .FirstOrDefault();
    }

    public static Deed? AnyRunOf1948D29(PlayersYear year)
    {
        return year.Phoenix2.Plays
            .Where(play => play.Chart is { Type: ChartType.Double } && play.Chart.Level == 29
                && play.Chart.Song.Name == "1948")
            .Select(play => Deed.With(year, play))
            .FirstOrDefault();
    }

    public static Deed? FirstInTheWorld(PlayersYear year)
    {
        var charts = year.Crowd.Charts.All;
        return year.Player.WorldPlaces.TryGetValue(MixEnum.Phoenix2, out var places)
            && WorldPlaces.BestOf(places, charts) is { Place: 1 } first
                ? new Deed { Chart = charts[first.ChartId], Number = first.NamesInFirst, Of = first.Names }
                : null;
    }
}
