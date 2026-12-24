using System.Text;
using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Parts;

public sealed record MachineDigit(string Id, int Width, string Path);

public static class MachineDigits
{
    public const int Height = 88;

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
            ['.'] = (24, [[(2, 66, 2), (24, 66, 2), (24, 88, 2), (2, 88, 2)]])
        };

    private static readonly IReadOnlyDictionary<char, MachineDigit> Digits = Shapes.ToDictionary(s => s.Key,
        s => new MachineDigit($"rc-g{(int)s.Key}", s.Value.Width, string.Concat(s.Value.Outlines.Select(Rounded))));

    public static IEnumerable<MachineDigit> All => Digits.Values;

    public static MachineDigit? Of(char letter)
    {
        return Digits.GetValueOrDefault(letter);
    }

    private static string Rounded((int X, int Y, int Round)[] corners)
    {
        var path = new StringBuilder();
        for (var i = 0; i < corners.Length; i++)
        {
            var corner = corners[i];
            path.Append(i == 0 ? 'M' : 'L').Append(Toward(corners[(i + corners.Length - 1) % corners.Length]))
                .Append('Q').Append(corner.X).Append(' ').Append(corner.Y).Append(' ')
                .Append(Toward(corners[(i + 1) % corners.Length]));

            string Toward((int X, int Y, int Round) next)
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
