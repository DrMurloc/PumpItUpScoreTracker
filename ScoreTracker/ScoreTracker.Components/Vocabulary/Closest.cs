namespace ScoreTracker.Components;

public static class Closest
{
    public static IReadOnlyList<Found<T>> Among<T>(IEnumerable<Found<T>> all, string typed)
    {
        var wanted = new Wanted(typed);
        return First(all.Where(each => wanted.In(each) != Closeness.Not), typed);
    }

    internal static IReadOnlyList<Found<T>> First<T>(IEnumerable<Found<T>> found, string typed)
    {
        var (wanted, whole) = (new Wanted(typed), typed.Trim());
        return found.GroupBy(each => each.Group).SelectMany(group => group.OrderBy(wanted.In).ThenBy(each => !each.Name.Equals(whole, StringComparison.OrdinalIgnoreCase))).ToArray();
    }
}
