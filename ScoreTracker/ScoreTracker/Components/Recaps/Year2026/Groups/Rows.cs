namespace ScoreTracker.Web.Components.Recaps.Year2026.Groups;

public static class Rows
{
    public static IReadOnlyList<T> FromTheMiddle<T>(this IEnumerable<T> closestFirst)
    {
        var row = new LinkedList<T>();
        foreach (var (one, i) in closestFirst.Select((one, i) => (one, i)))
            if (i % 2 == 0) row.AddLast(one);
            else row.AddFirst(one);

        return row.ToArray();
    }
}
