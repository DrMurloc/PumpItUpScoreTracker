namespace ScoreTracker.Communities.Domain;

internal static class PlayersCommunity
{
    public static string NamedLike(string place, int again = 1)
    {
        return again == 1 ? $"{place} (Community)" : $"{place} (Community {again})";
    }
}
