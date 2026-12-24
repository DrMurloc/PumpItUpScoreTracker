using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain;

internal static class RecapWriter
{
    private static readonly TimeSpan TheLastSong = TimeSpan.FromSeconds(150);

    public static Recap Write(RecapPlayer player, Everybody everybody,
        IReadOnlyDictionary<Badge2026, MeasuredBadge> badges, IReadOnlyDictionary<Achievement2026, Deed> achievements)
    {
        return new Recap(player.Id,
            new RecapSummary(player.IsSecondAccount)
            {
                Badges = badges.Where(badge => badge.Value.IsEarned).Select(badge => badge.Key).ToArray(),
                Achievements = achievements.ToDictionary(achievement => achievement.Key,
                    achievement => achievement.Value.InNumbers())
            },
            new RecapDeck(everybody.Edition.Mixes
                .Where(player.Scores.Mixes.ContainsKey)
                .Select(mix => FactsOf(player.Scores.Mixes[mix], player.WorldPlaces.GetValueOrDefault(mix), everybody))
                .ToArray()));
    }

    private static PlainFacts FactsOf(PlayerOnMix player, IReadOnlyList<AccountPlacement>? worldPlaces,
        Everybody everybody)
    {
        return new PlainFacts(player.Mix, player.Plays.Count, player.PassedCharts.Count, player.Sessions.Count,
            player.DatedPlays.Select(p => p.At.UtcDateTime.Date).Distinct().Count(),
            player.Sessions.Sum(s => (s[^1].At - s[0].At + TheLastSong).TotalHours),
            player.Plays.Sum(p => p.Chart.Song.Duration.TotalHours),
            HardestPassOf(player),
            WorldPlaces.BestOf(worldPlaces ?? Array.Empty<AccountPlacement>(), everybody.Charts[player.Mix]),
            AheadOfTheMost(player, everybody.BestPasses[player.Mix]));
    }

    private static HardestPass? HardestPassOf(PlayerOnMix player)
    {
        return player.PassedCharts.Values.Where(p => p.Chart.Type != ChartType.CoOp)
            .OrderByDescending(p => p.Chart.Level).ThenByDescending(p => p.BestScore)
            .ThenBy(p => p.Chart.FullName(), StringComparer.Ordinal)
            .Select(p => new HardestPass(p.Chart.Id, p.Chart.Level, p.BestScore))
            .FirstOrDefault();
    }

    private static AheadOf? AheadOfTheMost(PlayerOnMix player, BestPasses everybody)
    {
        return player.PassedCharts.Values.Where(p => p.BestScore != null)
            .Select(p => (p.Chart, Score: p.BestScore!.Value,
                People: everybody.PeopleBelow(p.Chart.Id, p.BestScore.Value)))
            .Where(p => p.People > 0)
            .OrderByDescending(p => p.People).ThenBy(p => p.Chart.FullName(), StringComparer.Ordinal)
            .Select(p => new AheadOf(p.Chart.Id, p.Score, p.People))
            .FirstOrDefault();
    }
}
