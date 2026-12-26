using System.Globalization;
using System.Text;
using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Parts;

public sealed record MachineDigit(string Id, int Width, string Path);

public static class MachineDigits
{
    public const int Height = 88;
    private const int Shoulder = 30;
    private const int Hip = 62;

    private static readonly IReadOnlyDictionary<char, (int Width, (int X, int Y, int Round)[][] Outlines)> Shapes =
        new Dictionary<char, (int, (int, int, int)[][])>
        {
            ['0'] = (64, [[(0, 0, 12), (64, 0, 12), (64, 88, 12), (0, 88, 12)],
                [(22, 22, 3), (42, 22, 3), (42, 66, 3), (22, 66, 3)]]),
            ['1'] = (40, [[(5, 0, 2), (40, 0, 12), (40, 88, 2), (17, 88, 2), (17, 22, 2), (0, 22, 2)]]),
            ['2'] = (64, [[(4, 0, 2), (64, 0, 12), (64, 55, 12), (22, 55, 3), (22, 66, 3), (64, 66, 2), (60, 88, 2),
                (0, 88, 12), (0, 33, 12), (42, 33, 3), (42, 22, 3), (0, 22, 2)]]),
            ['3'] = (64, [[(4, 0, 2), (64, 0, 12), (64, 88, 12), (0, 88, 2), (4, 66, 2), (42, 66, 3), (42, 55, 3),
                (10, 55, 2), (10, 33, 2), (42, 33, 3), (42, 22, 3), (0, 22, 2)]]),
            ['4'] = (66, [[(0, 0, 2), (22, 0, 2), (22, 37, 3), (43, 37, 3), (43, 0, 2), (65, 0, 2), (65, 88, 2),
                (43, 88, 2), (43, 59, 3), (0, 59, 12)]]),
            ['5'] = (64, [[(0, 0, 4), (64, 0, 2), (60, 22, 2), (22, 22, 3), (22, 33, 3), (64, 33, 12), (64, 88, 12),
                (0, 88, 2), (4, 66, 2), (42, 66, 3), (42, 55, 3), (0, 55, 12)]]),
            ['6'] = (64, [[(0, 0, 12), (63, 0, 2), (59, 22, 2), (22, 22, 3), (22, 33, 3), (64, 33, 12), (64, 88, 12),
                (0, 88, 12)], [(22, 55, 2), (42, 55, 2), (42, 66, 2), (22, 66, 2)]]),
            ['7'] = (62, [[(4, 0, 2), (62, 0, 10), (62, 30, 8), (42, 88, 2), (18, 88, 2), (39, 27, 4), (39, 22, 2),
                (0, 22, 2)]]),
            ['8'] = (64, [[(0, 0, 12), (64, 0, 12), (64, 88, 12), (0, 88, 12)],
                [(22, 21, 2), (42, 21, 2), (42, 33, 2), (22, 33, 2)],
                [(22, 55, 2), (42, 55, 2), (42, 67, 2), (22, 67, 2)]]),
            ['9'] = (64, [[(0, 0, 12), (64, 0, 12), (64, 88, 12), (1, 88, 2), (5, 66, 2), (42, 66, 3), (42, 55, 3),
                (0, 55, 12)], [(22, 22, 2), (42, 22, 2), (42, 33, 2), (22, 33, 2)]]),
            [','] = (24, [[(2, 66, 2), (24, 66, 3), (24, 84, 4), (14, 103, 1), (4, 103, 1), (10, 88, 1), (2, 88, 2)]]),
            ['.'] = (24, [[(2, 66, 2), (24, 66, 2), (24, 88, 2), (2, 88, 2)]]),
            ['%'] = (78, [[(0, 0, 8), (33, 0, 8), (33, 40, 8), (0, 40, 8)],
                [(12, 12, 2), (21, 12, 2), (21, 28, 2), (12, 28, 2)],
                [(45, 48, 8), (78, 48, 8), (78, 88, 8), (45, 88, 8)],
                [(57, 60, 2), (66, 60, 2), (66, 76, 2), (57, 76, 2)],
                [(52, 0, 2), (67, 0, 2), (26, 88, 2), (11, 88, 2)]]),
            ['?'] = (62, [[(4, 0, 2), (62, 0, 12), (62, 48, 8), (42, 60, 2), (20, 60, 2), (20, 44, 8), (40, 34, 3),
                (40, 22, 3), (0, 22, 2)], [(20, 68, 2), (42, 68, 2), (42, 88, 2), (20, 88, 2)]]),
            ['s'] = (56, [[(0, 22, 12), (54, 22, 2), (50, 41, 2), (22, 41, 3), (22, 46, 3), (56, 46, 12),
                (56, 88, 12), (0, 88, 2), (4, 69, 2), (34, 69, 3), (34, 64, 3), (0, 64, 12)]]),
            ['t'] = (42, [[(8, 4, 2), (30, 4, 2), (30, 22, 2), (42, 22, 2), (40, 41, 2), (30, 41, 2), (30, 69, 3),
                (42, 69, 2), (40, 88, 2), (8, 88, 12), (8, 41, 2), (0, 41, 2), (0, 22, 2), (8, 22, 2)]]),
            ['n'] = (56, [[(0, 22, 2), (56, 22, 12), (56, 88, 2), (34, 88, 2), (34, 41, 3), (22, 41, 3),
                (22, 88, 2), (0, 88, 2)]]),
            ['d'] = (56, [[(34, 0, 2), (56, 0, 2), (56, 88, 2), (0, 88, 12), (0, 22, 12), (34, 22, 2)],
                [(22, 41, 3), (34, 41, 3), (34, 69, 3), (22, 69, 3)]]),
            ['r'] = (40, [[(0, 22, 2), (40, 22, 2), (37, 41, 2), (22, 41, 3), (22, 88, 2), (0, 88, 2)]]),
            ['h'] = (56, [[(0, 0, 2), (22, 0, 2), (22, 22, 2), (56, 22, 12), (56, 88, 2), (34, 88, 2), (34, 41, 3),
                (22, 41, 3), (22, 88, 2), (0, 88, 2)]])
        };

    private static readonly IReadOnlyDictionary<char, MachineDigit> Digits = Shapes.ToDictionary(s => s.Key,
        s => new MachineDigit($"rc-g{(int)s.Key}", s.Value.Width, string.Concat(s.Value.Outlines.Select(Rounded))));

    public static IEnumerable<MachineDigit> All => Digits.Values;

    public static MachineDigit? Of(char letter)
    {
        return Digits.GetValueOrDefault(letter);
    }

    public static (int Width, IReadOnlyList<IReadOnlyList<(int X, int Y, int Round)>> Outlines) ShapeOf(char digit)
    {
        return Shapes[digit];
    }

    public static string WithLongerStems(char digit, double by)
    {
        return string.Concat(Shapes[digit].Outlines.Select(corners => Rounded(corners
            .Select(corner => ((double)corner.X, corner.Y + Pulled(corner.Y, by), (double)corner.Round)).ToArray())));
    }

    private static double Pulled(int y, double by)
    {
        return y switch
        {
            <= Shoulder => 0,
            < Hip => by / 2,
            _ => by
        };
    }

    private static string Rounded((int X, int Y, int Round)[] corners)
    {
        return Rounded(corners.Select(corner => ((double)corner.X, (double)corner.Y, (double)corner.Round)).ToArray());
    }

    public static string Rounded((double X, double Y, double Round)[] corners)
    {
        var path = new StringBuilder();
        for (var i = 0; i < corners.Length; i++)
        {
            var corner = corners[i];
            path.Append(i == 0 ? 'M' : 'L').Append(Toward(corners[(i + corners.Length - 1) % corners.Length]))
                .Append(CultureInfo.InvariantCulture, $"Q{corner.X:0.##} {corner.Y:0.##} ")
                .Append(Toward(corners[(i + 1) % corners.Length]));

            string Toward((double X, double Y, double Round) next)
            {
                var length = Math.Sqrt(Math.Pow(next.X - corner.X, 2) + Math.Pow(next.Y - corner.Y, 2));
                var share = Math.Min(corner.Round, length / 2) / length;
                return Invariant(
                    $"{corner.X + (next.X - corner.X) * share:0.00},{corner.Y + (next.Y - corner.Y) * share:0.00}");
            }
        }

        return path.Append('Z').ToString();
    }
}
