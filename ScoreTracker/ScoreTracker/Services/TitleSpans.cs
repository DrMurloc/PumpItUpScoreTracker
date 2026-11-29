namespace ScoreTracker.Web.Services;

public static class TitleSpans
{
    public static string Compact(string from, string to)
    {
        if (string.IsNullOrEmpty(from)) return to;
        if (string.IsNullOrEmpty(to) || from == to) return from;

        var common = 0;
        var max = Math.Min(from.Length, to.Length);
        while (common < max && from[common] == to[common]) common++;
        while (common > 0 && from[common - 1] != ' ' && from[common - 1] != '.') common--;

        var suffix = to[common..];
        return suffix.Length == 0 ? $"{from} → {to}" : $"{from} → {suffix}";
    }
}
