namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record OfficialPlacementEstimate(int Place, int BoardDepth, DateTimeOffset AsOf);

[ExcludeFromCodeCoverage]
public sealed record OfficialPumbilityBoard(string BoardName, DateTimeOffset AsOf,
    IReadOnlyList<decimal> DescendingValues)
{
    public int PlaceFor(decimal pool)
    {
        var above = 0;
        while (above < DescendingValues.Count && DescendingValues[above] > pool) above++;
        return above + 1;
    }

    public bool IsRanked(decimal pool)
    {
        return PlaceFor(pool) <= DescendingValues.Count;
    }
}

[ExcludeFromCodeCoverage]
public static class PumbilityBoards
{
    public const string Combined = "PUMBILITY";
    public const string Singles = "PUMBILITY Singles";
    public const string Doubles = "PUMBILITY Doubles";
}
