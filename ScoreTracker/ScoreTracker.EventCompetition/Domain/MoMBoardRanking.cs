namespace ScoreTracker.EventCompetition.Domain;

internal static class MoMBoardRanking
{
    public static IReadOnlyList<T> Order<T>(IEnumerable<T> sessions, Func<T, int> totalScore,
        Func<T, DateTimeOffset> publishedAt)
    {
        return sessions.OrderByDescending(totalScore).ThenBy(publishedAt).ToArray();
    }

    public static int LeverPlace(double mine, IEnumerable<double> board, bool higherIsBetter)
    {
        return 1 + board.Count(other => higherIsBetter ? other > mine : other < mine);
    }

    public static int SessionNumber<T>(IEnumerable<T> sessions, T session, Func<T, Guid> userId,
        Func<T, DateTimeOffset> publishedAt) where T : notnull
    {
        var mine = sessions.Where(s => userId(s).Equals(userId(session))).OrderBy(publishedAt).ToList();
        return mine.IndexOf(session) + 1;
    }
}
