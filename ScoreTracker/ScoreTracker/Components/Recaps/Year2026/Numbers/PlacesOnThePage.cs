using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public static class PlacesOnThePage
{
    private const int CostOfALine = 10_000;

    public static IReadOnlyList<string> For(IReadOnlyList<GroupOfNumbers> groups)
    {
        var heights = groups.Select(group => group.Height).ToArray();
        var (onAPhone, unfolded, wide) = (InColumns(1, heights), InColumns(2, heights), InColumns(3, heights));
        return heights.Select((height, i) => Invariant($"--q:{Area(unfolded[i], height)};--w:{Area(wide[i], height)};")
            + Invariant($"--yp:{onAPhone[i].Line};--yq:{unfolded[i].Line};--yw:{wide[i].Line}")).ToArray();
    }

    public static IReadOnlyList<(int Line, int Column)> InColumns(int columns, IReadOnlyList<int> heights)
    {
        return Enumerable.Range(0, (int)Math.Pow(columns, Math.Max(0, heights.Count - columns))).Select(way => PlacedBy(way, columns, heights))
            .MinBy(placed => placed.Cost).Places;
    }

    private static (IReadOnlyList<(int Line, int Column)> Places, int Cost) PlacedBy(int way, int columns, IReadOnlyList<int> heights)
    {
        var filled = new int[columns];
        var places = heights.Select((height, i) =>
        {
            var column = i < columns ? i : way / (int)Math.Pow(columns, i - columns) % columns;
            var line = filled[column];
            filled[column] += height;
            return (line + 1, column + 1);
        }).ToArray();
        return (places, filled.Max() * CostOfALine + filled.Sum(lines => lines * lines));
    }

    private static string Area((int Line, int Column) place, int height)
    {
        return Invariant($"{place.Line}/{place.Column}/span {height}/{place.Column + 1}");
    }
}
