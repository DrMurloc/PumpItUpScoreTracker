namespace ScoreTracker.Components;

internal readonly record struct TextChange(int From, int Cut, string Letters)
{
    public static TextChange Between(string was, string to)
    {
        var (from, least) = (0, Math.Min(was.Length, to.Length));
        while (from < least && was[from] == to[from]) from++;
        if (from > 0 && char.IsHighSurrogate(was[from - 1])) from--;
        var same = 0;
        while (same < least - from && was[^(same + 1)] == to[^(same + 1)]) same++;
        if (same > 0 && char.IsLowSurrogate(was[^same])) same--;
        return new TextChange(from, was.Length - from - same, to[from..^same]);
    }
}
