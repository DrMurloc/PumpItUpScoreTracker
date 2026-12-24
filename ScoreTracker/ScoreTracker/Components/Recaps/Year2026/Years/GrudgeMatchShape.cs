using ScoreTracker.Web.Components.Recaps.Parts;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class GrudgeMatchShape
{
    private static readonly IReadOnlyList<(double X, double Y, double Length, double Turn)> Rubble =
        [(-34, 16, 20, 40), (10, 22, 26, 12), (44, 8, 18, -34), (66, 34, 22, 28), (94, 12, 14, -50)];

    public static YearDrawing Draw(Stage s, IReadOnlyList<bool> passes)
    {
        var (u, width, top, floor) = (s.U, s.Width, s.Board.Top, s.Board.Floor);
        var first = s.Lead();
        var isBeaten = passes[^1];
        var runs = isBeaten ? passes.SkipLast(1).ToArray() : passes;
        var word = Row(s.Main, s.Board.Left, floor - 16 * u,
            s.SizeOf(s.Main, (isBeaten ? s.Board.Right : width - 176 * u) - s.Board.Left));
        var high = s.Board.By(26, 58, 40);
        var low = word[0].Y - word[0].Size * .76 - 26 * u;
        var each = (low - 6 * u - high) / runs.Count;
        var thick = Math.Clamp(each / u * .3, 1.9, 7);

        List<Spot> way = first.Count > 0
            ? [new Spot(-20, top), .. Rise(first[^1].End + 36 * u, top, high)]
            : [new Spot(-20, high)];
        for (var i = 0; i < runs.Count; i++)
        {
            var y = high + i * each;
            way.Add(new Spot(WallAt(y) + (runs[i] ? 54 : -14 - thick / 2) * u, y));
            if (i < runs.Count - 1)
                way.Add(new Spot(WallAt(y + each / 2) - (90 + 150 * (i * 37 % 11) / 11d) * u, y + each / 2));
        }

        way.Add(new Spot(-20, low + 8 * u));
        var foot = isBeaten ? low : floor + 20 * u;
        var light = new List<Drawn>
        {
            new Wall(Line([new Spot(WallAt(-600), -600), new Spot(WallAt(foot), foot)]),
                [("tomb-4", 26 * u), ("tomb-3", 16 * u), ("tomb-1", 3 * u)], false)
        };
        if (isBeaten)
            light.Add(new Wall(string.Concat(Rubble.Select(Stone)), [("tomb-4", 11 * u), ("tomb-3", 6 * u)], true));
        light.Add(s.Tube(Line(way), Gold, thick, way[0].Y, takes: .56, layers: 8));
        light.Add(s.Tube($"M-20 {N(floor)}H{N(isBeaten ? width + 20 : WallAt(floor) - 18 * u)}", Gold, 10, floor,
            isBeaten ? [floor] : [], .54, .2));
        return new YearDrawing(light, [.. first, .. StandUp(word, .54, .2)]);

        double WallAt(double y)
        {
            return width - 118 * u + (low - y) * Slant;
        }

        string Stone((double X, double Y, double Length, double Turn) stone)
        {
            var turn = stone.Turn / 57.3;
            return $"M{At(WallAt(low) + stone.X * u, low + stone.Y * u)}"
                   + $"l{At(Math.Cos(turn) * stone.Length * u, Math.Sin(turn) * stone.Length * u)}";
        }
    }
}
