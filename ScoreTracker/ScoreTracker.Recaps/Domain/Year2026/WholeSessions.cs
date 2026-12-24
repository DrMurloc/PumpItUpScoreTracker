namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class WholeSessions
{
    private const int PlaysAnImportSees = 45;

    public static IReadOnlyList<bool> Among(PlayerOnMix player, IReadOnlyList<DateTimeOffset> imports)
    {
        var seen = Seen(player.DatedPlays.Where(play => play.HasJudgments).Select(play => play.At).ToArray(), imports);
        return player.Sessions.Select(session => IsNearlyAllJudged(session)
            && seen.Any(stretch => stretch.From <= session[0].At && session[^1].At <= stretch.Until)).ToArray();
    }

    private static bool IsNearlyAllJudged(IReadOnlyList<RecapPlay> session)
    {
        return session.Count(play => play.HasJudgments) * 5 >= session.Count * 4;
    }

    private static IReadOnlyList<(DateTimeOffset From, DateTimeOffset Until)> Seen(
        IReadOnlyList<DateTimeOffset> judged, IEnumerable<DateTimeOffset> imports)
    {
        var stretches = new List<(DateTimeOffset From, DateTimeOffset Until)>();
        var before = 0;
        foreach (var import in imports)
        {
            while (before < judged.Count && judged[before] <= import) before++;
            if (before == 0) continue;

            var from = before < PlaysAnImportSees ? DateTimeOffset.MinValue : judged[before - PlaysAnImportSees];
            if (stretches.Count > 0 && from <= stretches[^1].Until) stretches[^1] = (stretches[^1].From, import);
            else stretches.Add((from, import));
        }

        return stretches;
    }
}
