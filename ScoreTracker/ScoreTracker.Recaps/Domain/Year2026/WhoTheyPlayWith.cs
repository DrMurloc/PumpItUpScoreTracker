using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class WhoTheyPlayWith
{
    private const int DatedPlaysToJudge = 50;
    private const int SongsOfAPartner = 3;
    private const int ChartsToCompare = 5;

    public static Measure? Partners(PlayersYear year)
    {
        var plays = year.Phoenix2.DatedPlays;
        return plays.Count >= DatedPlaysToJudge
            ? new Measure(year.Crowd.Together.SongsWithEachOther(year.Person, plays)
                .Count(other => other.Count() >= SongsOfAPartner))
            : null;
    }

    public static Measure? PlaysWithOnePartner(PlayersYear year)
    {
        return PlaysWithTheSamePerson(year).From(DatedPlaysToJudge) is { } measure
            ? measure with { Value = Math.Round(measure.Value, 3) }
            : null;
    }

    public static Share PlaysWithTheSamePerson(PlayersYear year)
    {
        return new Share(TheirPartner(year) is { Songs: >= SongsOfAPartner } partner ? partner.Songs : 0,
            year.Phoenix2.DatedPlays.Count);
    }

    public static Partner? TheirPartner(PlayersYear year)
    {
        return year.Crowd.Together.SongsWithEachOther(year.Person, year.Phoenix2.DatedPlays)
            .Select(other => new Partner(other.Key, other.Count(), PlayerOnMix.SessionsOf(other).Count))
            .OrderByDescending(partner => partner.Songs).ThenByDescending(partner => partner.Nights)
            .ThenBy(partner => partner.Person).FirstOrDefault();
    }

    public static Share PlaysWithSomebody(PlayersYear year)
    {
        return Share.Of(year.Phoenix2.DatedPlays,
            play => year.Crowd.Together.OthersAtTheSameMoment(year.Person, play).Any());
    }

    public static Measure? ChartsTheFeetWinBy(PlayersYear year)
    {
        return FeetAgainstHands(year.Player) is { } feet ? new Measure(feet) : null;
    }

    public static Measure? ChartsTheHandsWinBy(PlayersYear year)
    {
        return FeetAgainstHands(year.Player) is { } feet ? new Measure(-feet) : null;
    }

    public static IReadOnlyList<PassedBothWays> ChartsPassedBothWays(RecapPlayer player)
    {
        var hands = BestPassesOf(player, Platform.Keyboard);
        if (hands.Count == 0) return Array.Empty<PassedBothWays>();

        var feet = BestPassesOf(player, Platform.Pad);
        return hands.Where(chart => feet.ContainsKey(chart.Key))
            .Select(chart => new PassedBothWays(chart.Key, feet[chart.Key], chart.Value)).ToArray();
    }


    private static int? FeetAgainstHands(RecapPlayer player)
    {
        return ChartsPassedBothWays(player) is { Count: >= ChartsToCompare } charts
            ? charts.Sum(chart => Math.Sign(chart.Feet - chart.Hands))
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

internal readonly record struct PassedBothWays(Guid ChartId, int Feet, int Hands);

internal sealed record Partner(Guid Person, int Songs, int Nights);
