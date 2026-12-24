using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class WhoTheyPlayWith
{
    private const int DatedPlaysToJudge = 50;
    private const int SongsOfAPartner = 3;
    private const int ChartsPassedBothWays = 5;

    public static Measure? Partners(PlayersYear year)
    {
        return SongsWithEachPartner(year) is { } songs ? new Measure(songs.Count) : null;
    }

    public static Measure? PlaysWithOnePartner(PlayersYear year)
    {
        return SongsWithEachPartner(year) is { } songs
            ? new Measure(Math.Round(songs.DefaultIfEmpty(0).Max() / (double)year.Phoenix2.DatedPlays.Count, 3))
            : null;
    }

    public static Measure? ChartsTheFeetWinBy(PlayersYear year)
    {
        return FeetAgainstHands(year.Player);
    }

    public static Measure? ChartsTheHandsWinBy(PlayersYear year)
    {
        return FeetAgainstHands(year.Player) is { } feet ? new Measure(-feet.Value) : null;
    }

    private static IReadOnlyList<int>? SongsWithEachPartner(PlayersYear year)
    {
        var plays = year.Phoenix2.DatedPlays;
        return plays.Count >= DatedPlaysToJudge
            ? year.Crowd.Together.SongsWithEachOther(year.Person, plays).Values
                .Where(songs => songs >= SongsOfAPartner).ToArray()
            : null;
    }

    private static Measure? FeetAgainstHands(RecapPlayer player)
    {
        var hands = BestPassesOf(player, Platform.Keyboard);
        if (hands.Count < ChartsPassedBothWays) return null;

        var feet = BestPassesOf(player, Platform.Pad);
        var passedBothWays = hands.Keys.Where(feet.ContainsKey).ToArray();
        return passedBothWays.Length >= ChartsPassedBothWays
            ? new Measure(passedBothWays.Sum(chart => Math.Sign(feet[chart] - hands[chart])))
            : null;
    }

    private static IReadOnlyDictionary<Guid, int> BestPassesOf(RecapPlayer player, Platform platform)
    {
        return player.Scores.Mixes.Where(mix => MixProfiles.For(mix.Key).Platform == platform)
            .SelectMany(mix => mix.Value.PassedCharts.Values)
            .Where(passed => passed.BestScore != null)
            .GroupBy(passed => passed.Chart.Id, passed => passed.BestScore!.Value)
            .ToDictionary(chart => chart.Key, chart => chart.Max());
    }
}
