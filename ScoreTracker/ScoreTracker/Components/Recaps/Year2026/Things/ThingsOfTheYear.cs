using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Year2026.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Things;

public sealed class ThingsOfTheYear
{
    private readonly IReadOnlyDictionary<Achievement2026, Thing> _achievements;
    private readonly IReadOnlyDictionary<Badge2026, Thing> _badges;
    private readonly IReadOnlyDictionary<PlayerType2026, Thing> _types;
    private readonly IReadOnlyDictionary<KindOfYear2026, Thing> _years;

    public ThingsOfTheYear(RecapDeck deck, RecapShared shared, RecapSummary yours)
    {
        var holders = deck.TheWholeSet?.HoldersWithYou
            ?? new Holders(shared.PlayersOnPhoenix2, shared.PlayersOnRise, shared.BadgeHolders, shared.AchievementHolders);
        var types = deck.Type?.Players ?? shared.PlayersOfEachType;
        var years = deck.Year?.Players ?? shared.PlayersOfEachKind;
        Players = (types.Values.Sum(), years.Values.Sum(), holders.PlayersOnPhoenix2);
        _types = Enum.GetValues<PlayerType2026>().ToDictionary(type => type,
            type => new Thing(types.GetValueOrDefault(type), Players.WithAType, yours.Type == type) { Type = type });
        _years = Enum.GetValues<KindOfYear2026>().ToDictionary(year => year,
            year => new Thing(years.GetValueOrDefault(year), Players.WithARecap, yours.Year == year) { Year = year });
        _badges = Enum.GetValues<Badge2026>().Select(badge => new Thing(holders.OfBadges.GetValueOrDefault(badge),
                holders.PlayersOnPhoenix2, yours.Badges.Contains(badge)) { Badge = badge })
            .Select(thing => thing.IsAmongPlayersOfRise ? thing with { Of = holders.PlayersOnRise } : thing)
            .ToDictionary(thing => thing.Badge!.Value);
        _achievements = Enum.GetValues<Achievement2026>().ToDictionary(achievement => achievement,
            achievement => new Thing(holders.OfAchievements.GetValueOrDefault(achievement), holders.PlayersOnPhoenix2,
                yours.Achievements.ContainsKey(achievement)) { Achievement = achievement });
        MostCommonFirst = _types.Values.Concat(_years.Values).Concat(_badges.Values).Concat(_achievements.Values)
            .OrderByDescending(thing => thing.Holders).ToArray();
    }

    public (int WithAType, int WithARecap, int OnPhoenix2) Players { get; }

    public IReadOnlyList<Thing> MostCommonFirst { get; }

    public Thing Of(PlayerType2026 type)
    {
        return _types[type];
    }

    public Thing Of(KindOfYear2026 year)
    {
        return _years[year];
    }

    public Thing Of(Badge2026 badge)
    {
        return _badges[badge];
    }

    public Thing Of(Achievement2026 achievement)
    {
        return _achievements[achievement];
    }

    public Thing? Of(Proof proof)
    {
        return proof switch
        {
            BadgeProof badge => Of(badge.Badge),
            AchievementProof achievement => Of(achievement.Achievement()),
            _ => null
        };
    }

    public IEnumerable<Thing> BadgesAndAchievementsOf(RecapSummary summary)
    {
        return summary.Badges.Select(Of).Concat(summary.Achievements.Keys.Select(Of)).OrderBy(thing => thing.Rarity);
    }

    public IEnumerable<Thing> TypeAndYearOf(RecapSummary summary)
    {
        if (summary.Type is { } type) yield return Of(type);
        if (summary.Year is { } year) yield return Of(year);
    }
}
