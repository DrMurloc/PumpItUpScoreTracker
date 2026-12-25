using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Parts;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class DebutShape
{
    private const int Moments = 8;

    private static readonly IReadOnlyList<(double X, double Y, double Reach)> Rays =
        [(0, -1, 98), (0, 1, 46), (-1, 0, 82), (.7, -.7, 54), (-.7, -.7, 54), (-.7, .7, 40), (.7, .7, 40)];

    public static YearDrawing Draw(Stage s, IReadOnlyList<SoFar> soFar)
    {
        var u = s.U;
        var spark = new Spot(s.Board.Left + 84 * u, s.Board.Floor - s.Board.By(14, 26, 26) * u);
        var x = spark.X + 74 * u;
        var size = s.SizeOf(s.Main, s.Board.Right - x - 18 * u, s.Board.BiggestLetters * 1.1);
        var end = x + WidthOf(s.Main) * size / 100;
        var high = spark.Y - s.Board.By(122, 118, 150);
        var way = new List<Spot> { spark, new(x - 10 * u, spark.Y) };
        way.AddRange(Softened(soFar).Skip(1).Select((share, i) =>
            new Spot(x + (end - x) * (i + 1) / (Moments - 1), spark.Y - share * (spark.Y - high))));
        way.AddRange([new Spot(end + 80 * u, high), new Spot(s.Width + 20, high)]);

        var word = Within(letters => Ride(Row(s.Main, x, 0, letters), at => On(way, at), 17 * u, .6), size,
            s.Board.Right + 14 * u);
        var rays = string.Concat(Rays.Select(ray => Line(
        [
            new Spot(spark.X + ray.X * 24 * u, spark.Y + ray.Y * 24 * u),
            new Spot(spark.X + ray.X * ray.Reach * u, spark.Y + ray.Y * ray.Reach * u)
        ])));
        return new YearDrawing(
        [
            s.Tube(Curve(way), Gold, 10, right: [high], from: .16),
            s.Tube(rays, Gold, 5.5, takes: .18, layers: 10),
            new Dot(spark.X, spark.Y, 12 * u, "white", 0)
        ], [.. s.Lead(), .. StandUp(word, .16, .5)]);
    }

    private static double[] Softened(IReadOnlyList<SoFar> soFar)
    {
        var shares = soFar.Count > 2
            ? Grown(soFar, Moments)
            : Enumerable.Range(0, Moments).Select(i => Math.Pow(i / (Moments - 1d), 1.6)).ToArray();
        return shares.Select((share, i) =>
            i is > 0 and < Moments - 1 ? (shares[i - 1] + 2 * share + shares[i + 1]) / 4 : share).ToArray();
    }

    private static (double Height, double Slope) On(IReadOnlyList<Spot> way, double x)
    {
        var next = Math.Max(1, way.TakeWhile(spot => spot.X < x).Count());
        var (from, to) = (way[next - 1], way[next]);
        var slope = (to.Y - from.Y) / (to.X - from.X);
        return (from.Y + slope * (x - from.X), slope);
    }
}
