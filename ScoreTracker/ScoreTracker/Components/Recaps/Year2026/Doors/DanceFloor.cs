using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Doors;

public sealed record DanceFloor(IReadOnlyList<IReadOnlyList<(double Middle, string Path)>> RowsBehind,
    IReadOnlyList<(double Middle, string Path)> InFront)
{
    private const int SongsInFront = 6;
    private const int SongsAtMost = 102;
    private const double Horizon = 8.6;
    private const double NearEdge = 580;

    public static DanceFloor Of(int songs)
    {
        var front = Math.Min(SongsInFront, songs);
        var rest = Math.Min(songs, SongsAtMost) - front;
        var columns = rest <= SongsInFront ? SongsInFront : Math.Max(12, (int)Math.Ceiling(rest / 4d));
        return new DanceFloor(Enumerable.Range(0, rest).Chunk(columns).Select((row, i) => (IReadOnlyList<(double, string)>)row.Select((_, column) =>
        {
            var from = (column + (columns - row.Length) / 2d) / columns;
            return (from + .5 / columns, Panel(from, from + 1d / columns, Edge(2 + i), Edge(3 + i), 6));
        }).ToArray()).ToArray(), Enumerable.Range(0, front).Select(i => ((i + .5) / front,
            Panel((double)i / front, (i + 1d) / front, NearEdge, Edge(2), 8))).ToArray());
    }

    private static double Edge(int row)
    {
        return Horizon + 1 / (.00175 + row * .00034);
    }

    private static double WideAt(double y)
    {
        return 900 * (y - Horizon) / (NearEdge - Horizon);
    }

    private static double Across(double share, double y)
    {
        return 375 + (share - .5) * WideAt(y);
    }

    private static string Panel(double from, double to, double near, double far, double gap)
    {
        var half = gap / 900;
        return Invariant($"M{Across(from + half, far):0.#} {far:0.0}L{Across(to - half, far):0.#} {far:0.0} ")
            + Invariant($"{Across(to - half, near):0.#} {near:0.0} {Across(from + half, near):0.#} {near:0.0}Z");
    }
}
