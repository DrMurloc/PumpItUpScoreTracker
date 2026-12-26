using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Things;

public enum KindOfThing
{
    Type,
    Year,
    Badge,
    Achievement
}

public static class KindsOfThings
{
    public static string Key(this KindOfThing kind)
    {
        return kind.ToString().ToLowerInvariant();
    }
}

public sealed record Thing(int Holders, int Of, bool IsYours)
{
    public PlayerType2026? Type { get; init; }

    public KindOfYear2026? Year { get; init; }

    public Badge2026? Badge { get; init; }

    public Achievement2026? Achievement { get; init; }

    public KindOfThing Kind => Type != null ? KindOfThing.Type
        : Year != null ? KindOfThing.Year
        : Badge != null ? KindOfThing.Badge
        : KindOfThing.Achievement;

    public string Key => $"{Kind.Key()}-{(object?)Type ?? (object?)Year ?? (object?)Badge ?? Achievement}";

    public bool NamesItsHolder => Badge == Badge2026.AWildNameAppeared;

    public bool IsAmongPlayersOfRise => Badge is Badge2026.FeetFirst or Badge2026.LookNoFeet;

    public double Rarity => Of > 0 ? (double)Holders / Of : 0;

    public bool IsHeldBy(RecapSummary summary)
    {
        return (Type != null && summary.Type == Type) || (Year != null && summary.Year == Year)
            || (Badge is { } badge && summary.Badges.Contains(badge))
            || (Achievement is { } achievement && summary.Achievements.ContainsKey(achievement));
    }
}
