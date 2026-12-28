namespace ScoreTracker.Communities.Domain;

internal static class PlayersCommunity
{
    private const int LongestName = 450;

    public static string NamedLike(string place, int again = 1)
    {
        var ending = again == 1 ? " (Community)" : $" (Community {again})";
        var kept = Math.Min(place.Length, LongestName - ending.Length);
        if (kept < place.Length && char.IsHighSurrogate(place[kept - 1])) kept--;
        return place[..kept] + ending;
    }
}
