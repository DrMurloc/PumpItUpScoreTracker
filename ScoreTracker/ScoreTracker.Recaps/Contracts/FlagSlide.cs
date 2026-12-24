namespace ScoreTracker.Recaps.Contracts;

public sealed record FlagSlide(string Country, IReadOnlyList<Somebody> Others, int Known)
{
    private const int OfAnotherTypeAtLeast = 10;
    private const int TypesNamed = 3;
    private const int KnownWorthTelling = 3;

    public int? WorldBoards { get; init; }

    public int Players()
    {
        return Others.Count + 1;
    }

    public bool KnowsSomeOfThem()
    {
        return Known >= KnownWorthTelling;
    }

    public IReadOnlyList<PlayersOfAType> MostCommonTypesBeside(PlayerType2026? own)
    {
        var others = Others.ByType().Where(type => type.Type != own).ToArray();
        return others.Sum(type => type.Players) >= OfAnotherTypeAtLeast
            ? others.Take(TypesNamed).ToArray()
            : Array.Empty<PlayersOfAType>();
    }
}
