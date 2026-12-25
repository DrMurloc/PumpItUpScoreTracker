using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain;

internal static class RecapWriter
{
    private static readonly TimeSpan TheLastSong = TimeSpan.FromSeconds(150);

    public static Recap Write(TheirYear year, WhoTheyAre who, IReadOnlyDictionary<Achievement2026, Deed> achievements,
        Morning morning)
    {
        var player = year.Year.Player;
        return new Recap(player.Id,
            new RecapSummary(player.IsSecondAccount)
            {
                Rules = RulesOf2026.Version,
                Type = who.Type?.Type,
                BehindTheType = who.Type?.Behind,
                Year = who.What.Kind,
                Badges = Badges.All.Keys.Where(year.Year.Holds).ToArray(),
                Achievements = achievements.ToDictionary(achievement => achievement.Key,
                    achievement => achievement.Value.InNumbers())
            },
            Deck2026.Of(year, who, achievements, morning.Edition.Mixes.Where(player.Scores.Mixes.ContainsKey)
                .Select(mix => FactsOf(player.Scores.Mixes[mix], year.Year.Person, player.WorldPlaces.GetValueOrDefault(mix), morning))
                .ToArray(), morning));
    }

    private static PlainFacts FactsOf(PlayerOnMix player, Guid person, IReadOnlyList<AccountPlacement>? worldPlaces, Morning morning)
    {
        return new PlainFacts(player.Mix, player.Plays.Count, player.PassedCharts.Count, player.Sessions.Count,
            player.DatedPlays.Select(p => p.At.UtcDateTime.Date).Distinct().Count(),
            player.Sessions.Sum(s => (s[^1].At - s[0].At + TheLastSong).TotalHours),
            player.Plays.Sum(p => p.Chart.Song.Duration.TotalHours),
            HardestPassOf(player),
            WorldPlaces.BestOf(worldPlaces ?? Array.Empty<AccountPlacement>(), morning.Charts[player.Mix]),
            AheadOfTheMost.Of(player, person, morning.BestPasses[player.Mix]));
    }

    private static HardestPass? HardestPassOf(PlayerOnMix player)
    {
        return player.PassedCharts.Values.Where(p => p.Chart.Type != ChartType.CoOp)
            .OrderByDescending(p => p.Chart.Level).ThenByDescending(p => p.BestScore)
            .ThenBy(p => p.Chart.FullName(), StringComparer.Ordinal)
            .Select(p => new HardestPass(p.Chart.Id, p.Chart.Level, p.BestScore))
            .FirstOrDefault();
    }
}
