using ScoreTracker.Web.Components.Recaps.Parts;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class LastDanceShape
{
    private const double BiggestInTwoRows = 146;

    public static YearDrawing Draw(Stage s, int days)
    {
        var (u, width, top, floor) = (s.U, s.Width, s.Board.Top, s.Board.Floor);
        var first = s.Lead();
        var half = (s.Main.Count + 1) / 2;
        var isInTwoRows = s.Board.Shape == ScreenShape.Tall && s.Main.Count > 1;
        IReadOnlyList<IReadOnlyList<string>> rows = isInTwoRows
            ? [s.Main.Take(half).ToArray(), s.Main.Skip(half).ToArray()]
            : [s.Main];
        var bow = 92 * u;
        var room = s.Board.Right - s.Board.Left;
        var size = isInTwoRows
            ? Math.Min(s.SizeOf(rows[0], room - 20 * u, BiggestInTwoRows), s.SizeOf(rows[1], room - bow, BiggestInTwoRows))
            : s.SizeOf(s.Main, room - bow);
        double[] floors = isInTwoRows ? [floor - size * .74 - 46 * u, floor] : [floor];

        var word = rows.SelectMany((words, i) => Within(
            letters => Ride(Row(words, s.Board.Left + (isInTwoRows && i == 0 ? 32 : 6) * u, 0, letters),
                x => (Sway(x, floors[i]), Math.Cos(TurnAt(x)) * 12 * u * 2 * Math.PI / (size * 1.5)), 17 * u, .5), size,
            s.Board.Right - (i == rows.Count - 1 ? bow : 0))).ToList();
        var from = word[^1].End + 10 * u;
        var foot = Sway(from, floor);

        var light = new List<Drawn> { s.Tube(Loops(), Gold, 10, top, [top], takes: .42) };
        if (isInTwoRows)
            light.Add(s.Tube(Wave(floors[0], width + 20), Gold, 10, Sway(-20, floors[0]), [Sway(width + 20, floors[0])],
                .3, .26));
        light.Add(s.Tube(Wave(floor, from) + $"C{Bow(34, -4)} {Bow(26, 60)} {Bow(34, 96)}C{Bow(42, 132)} {Bow(82, 128)} {Bow(80, 88)}",
            Gold, 10, Sway(-20, floor), from: isInTwoRows ? .46 : .34, takes: isInTwoRows ? .34 : .46));
        light.Add(new Dot(from + 79 * u, foot - 82 * u, 15 * u, Gold, .78));
        return new YearDrawing(light, [.. first, .. StandUp(word, .34, .34)]);

        double TurnAt(double x)
        {
            return (x - s.Board.Left) / (size * 1.5) * 2 * Math.PI;
        }

        double Sway(double x, double y)
        {
            return y + Math.Sin(TurnAt(x)) * 12 * u;
        }

        string Bow(double x, double y)
        {
            return At(from + x * u, foot - y * u);
        }

        string Wave(double y, double to)
        {
            var way = new List<Spot>();
            for (var x = -20d; x < to - 4 * u; x += size * .3) way.Add(new Spot(x, Sway(x, y)));
            way.Add(new Spot(to, Sway(to, y)));
            return Curve(way);
        }

        string Loops()
        {
            var turns = Math.Clamp(days, 2, 3);
            var start = Math.Max(End(first, s.Board.Left) + 24 * u,
                s.Board.Shape == ScreenShape.Square ? s.PastTheWords : 0);
            var tall = Math.Min(Math.Min(top - 44 * u, 172 * u), (width - 30 * u - start) / turns * .96);
            var wide = tall * 1.06;
            var each = Math.Min((width - 20 * u - start) / turns, wide * 1.5);
            return $"M-20 {N(top)}" + string.Concat(Enumerable.Range(0, turns).Select(i =>
            {
                var x = start + i * each + (each - wide) / 2;
                return $"H{N(x)}C{On(1, 0)} {On(1.1, 1)} {On(.6, 1)}C{On(.1, 1)} {On(.26, 0)} {On(1, 0)}";

                string On(double across, double up)
                {
                    return At(x + across * wide, top - up * tall);
                }
            })) + $"H{N(width + 20)}";
        }
    }
}
