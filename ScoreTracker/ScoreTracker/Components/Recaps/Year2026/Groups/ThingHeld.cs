using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Groups;

public sealed record ThingHeld(int Holders, int Of)
{
    public Badge2026? Badge { get; private init; }

    public Achievement2026? Achievement { get; private init; }

    public bool IsYoursToo { get; private init; }

    public bool NamesItsHolder => Badge == Badge2026.AWildNameAppeared;

    public string Key => $"{Badge?.ToString() ?? Achievement.ToString()}{(IsYoursToo ? KindOfPlayer.YouToo : null)}";

    private double Rarity => Of > 0 ? (double)Holders / Of : 0;

    public static IReadOnlyList<ThingHeld> By(RecapSummary summary, RecapSummary yours, RecapShared shared)
    {
        return summary.Badges.Select(badge => new ThingHeld(shared.BadgeHolders.GetValueOrDefault(badge),
                    badge is Badge2026.FeetFirst or Badge2026.LookNoFeet ? shared.PlayersOnRise : shared.PlayersOnPhoenix2)
                { Badge = badge, IsYoursToo = yours.Badges.Contains(badge) })
            .Concat(summary.Achievements.Keys.Select(achievement => new ThingHeld(
                    shared.AchievementHolders.GetValueOrDefault(achievement), shared.PlayersOnPhoenix2)
                { Achievement = achievement, IsYoursToo = yours.Achievements.ContainsKey(achievement) }))
            .OrderBy(thing => thing.Rarity).ToArray();
    }
}
