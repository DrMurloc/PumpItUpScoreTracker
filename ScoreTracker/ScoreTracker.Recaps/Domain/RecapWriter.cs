using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain;

internal static class RecapWriter
{
    private static readonly TimeSpan TheLastSong = TimeSpan.FromSeconds(150);

    private static readonly IReadOnlyList<Badge2026> AboutOneThing = new[]
    {
        Badge2026.TheNationalAnthem, Badge2026.FanClubPresident, Badge2026.OneFolderAtATime
    };

    public static RecapSummary Summary(PlayersYear year, WhoTheyAre who, IReadOnlyDictionary<Achievement2026, Deed> achievements)
    {
        return new RecapSummary(year.Player.IsSecondAccount)
        {
            Rules = RulesOf2026.Version,
            Type = who.Type?.Type,
            BehindTheType = who.Type?.Behind,
            Year = who.What.Kind,
            Badges = Badges.All.Keys.Where(year.Holds).ToArray(),
            Achievements = achievements.ToDictionary(achievement => achievement.Key, achievement => achievement.Value.InNumbers()),
            WhatNumbersDontTell = AboutOneThing.Where(year.Holds).Select(badge => (Proof?)year.ProofOf(badge, year.Crowd.MostPeople))
                .Concat(achievements.Select(done => AchievementProofs.WhatNumbersDontTell(done.Key, done.Value))).OfType<Proof>().ToArray()
        };
    }

    public static Recap Write(TheirYear year, WhoTheyAre who, IReadOnlyDictionary<Achievement2026, Deed> achievements,
        RecapSummary summary, Others others)
    {
        var player = year.Year.Player;
        return new Recap(player.Id, summary, Deck2026.Of(year, who, achievements, summary,
            others.Everybody.There.Edition.Mixes.Where(player.Scores.Mixes.ContainsKey)
                .Select(mix => FactsOf(player.Scores.Mixes[mix], year.Year, player.WorldPlaces.GetValueOrDefault(mix), others)).ToArray(), others));
    }

    private static PlainFacts FactsOf(PlayerOnMix player, PlayersYear year, IReadOnlyList<AccountPlacement>? worldPlaces, Others others)
    {
        return new PlainFacts(player.Mix, player.Plays.Count, player.PassedCharts.Count, player.Sessions.Count,
            year.Clock.DaysOf(player.DatedPlays).Count,
            player.Sessions.Sum(s => (s[^1].At - s[0].At + TheLastSong).TotalHours),
            player.Plays.Sum(p => p.Chart.Song.Duration.TotalHours),
            HardestPassOf(player),
            WorldPlaces.BestOf(worldPlaces ?? Array.Empty<AccountPlacement>(), others.Everybody.There.Charts[player.Mix]),
            AheadOfTheMost.Of(player, others.BestPassesOn(player)));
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
