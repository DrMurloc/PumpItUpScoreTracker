namespace ScoreTracker.ChartComments.Domain;

internal static class CommentSourceKeys
{
    private const string Prefix = "chart-comment:";

    public static string For(Guid commentId)
    {
        return $"{Prefix}{commentId:N}";
    }

    public static Guid? TryParse(string sourceKey)
    {
        if (!sourceKey.StartsWith(Prefix, StringComparison.Ordinal)) return null;

        return Guid.TryParseExact(sourceKey[Prefix.Length..], "N", out var id) ? id : null;
    }
}
