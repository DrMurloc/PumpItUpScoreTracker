namespace ScoreTracker.Domain.Services;

public static class Placements
{
    public static IEnumerable<(T Item, int Place)> Olympic<T, TValue>(IEnumerable<T> items, Func<T, TValue> value)
    {
        var place = 1;
        foreach (var group in items.GroupBy(value).OrderByDescending(g => g.Key))
        {
            var groupPlace = place;
            foreach (var item in group)
            {
                yield return (item, groupPlace);
                place++;
            }
        }
    }
}
