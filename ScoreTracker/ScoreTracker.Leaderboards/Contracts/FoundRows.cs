namespace ScoreTracker.Leaderboards.Contracts;

public sealed record FoundRows<TRow>(IReadOnlyList<TRow> Rows, int Page, int Pages)
{
    public static FoundRows<TRow> In(IReadOnlyList<TRow> ranked, Func<TRow, string> nameOf, string? find, int page)
    {
        var typed = find?.Trim() ?? string.Empty;
        var found = ranked.Where(r => nameOf(r).Contains(typed, StringComparison.OrdinalIgnoreCase)).ToArray();
        var pages = LeaderboardPage.PageOf(Math.Max(found.Length, 1) - 1);
        var shown = Math.Clamp(page, 1, pages);
        return new FoundRows<TRow>(
            found.Skip((shown - 1) * LeaderboardPage.Size).Take(LeaderboardPage.Size).ToArray(), shown, pages);
    }
}
