namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record Somebody(Guid Id, PlayerType2026? Type)
{
    public static Somebody Unnamed(PlayerType2026? type)
    {
        return new Somebody(Guid.Empty, type);
    }
}

public static class People
{
    public static IReadOnlyList<PlayersOfAType> ByType(this IEnumerable<Somebody> people)
    {
        return people.Where(one => one.Type != null).GroupBy(one => one.Type!.Value)
            .Select(together => new PlayersOfAType(together.Key, together.Count()))
            .OrderByDescending(type => type.Players).ThenBy(type => type.Type.ToString(), StringComparer.Ordinal)
            .ToArray();
    }
}

[ExcludeFromCodeCoverage]
public sealed record PlayersOfAType(PlayerType2026 Type, int Players);
