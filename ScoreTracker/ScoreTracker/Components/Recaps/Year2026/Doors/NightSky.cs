using System.Text;
using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Doors;

public static class NightSky
{
    public const double Radius = 560;
    private const double MiddleX = 375;
    private const double MiddleY = 634;
    private const double Tilt = .62;
    private const int LightsAtMost = 900;
    private const int SpotsTriedAtMost = 12_000;
    private const int RowsOfACrowd = 6;
    private const int Sizes = 4;

    public static double GroundAt(double besideTheMiddle)
    {
        return MiddleY - Math.Sqrt(Radius * Radius - besideTheMiddle * besideTheMiddle);
    }

    public static IReadOnlyList<(string? Dark, string? Lit, double Size)> Lights(int boards, int stillThere, double lowest)
    {
        var most = Math.Min(boards, LightsAtMost);
        var lit = (int)Math.Round(most * (double)stillThere / Math.Max(1, boards), MidpointRounding.AwayFromZero);
        var spots = new List<(double X, double Y, double Near)>();
        for (var tried = Math.Max(60, most * 5); spots.Count < most && tried < SpotsTriedAtMost; tried = (int)Math.Ceiling(tried * 1.06))
        {
            spots.Clear();
            for (var i = 0; i < tried; i++)
                if (SpotOnTheGlobe(i, tried, lowest) is { } spot)
                    spots.Add(spot);
        }

        var dice = new Dice(77);
        var chosen = spots.Select(spot => (Turn: dice.Roll(), spot)).OrderBy(one => one.Turn).Take(most).Select(one => one.spot).ToArray();
        var size = most switch { > 400 => 2.4, > 60 => 3.1, _ => 4.6 };
        return Enumerable.Range(0, Sizes).Select(near => (DotsOf(chosen.Skip(lit), near), DotsOf(chosen.Take(lit), near),
            size * (.62 + .16 * near))).ToArray();
    }

    public static (double Line, IReadOnlyList<(string Bodies, string Heads, int Bright)> Rows) Crowd(int people)
    {
        var tall = people switch { > 90 => 30, > 44 => 34, > 16 => 40, _ => 46 };
        var step = Math.Min(tall * .78, 56);
        var inARow = Math.Min(people, (int)Math.Floor(690 / step));
        var drawn = Math.Min(people, inARow * RowsOfACrowd);
        var rows = (int)Math.Ceiling((double)drawn / inARow);
        var dice = new Dice(41);
        return (tall * .1, Enumerable.Range(0, rows).Select(row =>
        {
            var (bodies, heads) = (new StringBuilder(), new StringBuilder());
            var here = Math.Min(inARow, drawn - row * inARow);
            var foot = Radius - tall * (1.12 + row * .54);
            for (var i = 0; i < here; i++)
            {
                var turn = ((i - (here - 1) / 2d + (row % 2 == 1 ? .5 : 0)) * step + dice.Roll() * 4 - 2) / Radius;
                var high = tall * (.92 + dice.Roll() * .16 + row * .03);
                var wave = .2 + dice.Roll() * .1;
                bodies.Append(row == rows - 1
                    ? $"M{At(-.15, 0)}L{At(0, .36)}L{At(.15, 0)}M{At(0, .36)}"
                    : $"M{At(0, .12)}").Append($"L{At(0, .6)}M{At(-wave, 1)}L{At(0, .6)}L{At(wave, .98)}");
                heads.Append($"M{At(0, .82)}h0");

                string At(double across, double up)
                {
                    var (sin, cos) = (Math.Sin(turn), Math.Cos(turn));
                    return Invariant($"{MiddleX + (foot + up * high) * sin + across * high * cos:0.#} ")
                        + Invariant($"{MiddleY - (foot + up * high) * cos + across * high * sin:0.#}");
                }
            }

            return (bodies.ToString(), heads.ToString(),
                rows > 1 ? 32 + (int)Math.Round(row * 36d / (rows - 1), MidpointRounding.AwayFromZero) : 52);
        }).ToArray());
    }

    private static (double X, double Y, double Near)? SpotOnTheGlobe(int i, int of, double lowest)
    {
        var up = 1 - 2 * (i + .5) / of;
        var ring = Math.Sqrt(1 - up * up);
        var turn = i * Math.PI * (3 - Math.Sqrt(5));
        var (across, deep) = (Math.Cos(turn) * ring, Math.Sin(turn) * ring);
        var high = up * Math.Cos(Tilt) + deep * Math.Sin(Tilt);
        var near = deep * Math.Cos(Tilt) - up * Math.Sin(Tilt);
        var (x, y) = (MiddleX + across * Radius, MiddleY - high * Radius);
        return near > .12 && y < lowest && x is > 8 and < 742 ? (x, y, near) : null;
    }

    private static string? DotsOf(IEnumerable<(double X, double Y, double Near)> lights, int size)
    {
        var dots = string.Concat(lights.Where(light => Math.Min(Sizes - 1, (int)Math.Floor(light.Near * 4.6)) == size)
            .Select(light => Invariant($"M{light.X:0.#} {light.Y:0.#}h0")));
        return dots.Length > 0 ? dots : null;
    }

    private sealed class Dice(long seed)
    {
        public double Roll()
        {
            seed = seed * 16_807 % 2_147_483_647;
            return seed / 2_147_483_647d;
        }
    }
}
