using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Doors;

public static class WallOfDoors
{
    private const int FewestDoors = 2;
    private const double RowIsWide = 60;

    private static readonly IReadOnlyList<(string Screen, IReadOnlyList<string> Rows)> Screens =
    [
        ("p", ["11", "111", "22", "122", "222", "1222", "2222", "12222", "22222", "122222", "222222"]),
        ("t", ["11", "111", "22", "122", "222", "232", "323", "333", "2323", "3323", "3333"]),
        ("q", ["2", "12", "22", "23", "33", "232", "323", "333", "343", "434", "444"]),
        ("w", ["2", "3", "22", "23", "33", "34", "44", "333", "343", "434", "444"])
    ];

    public static string StyleOf(int doors)
    {
        return string.Join(';', Screens.Select(screen => $"--{screen.Screen}:{screen.Rows[doors - FewestDoors].Length}"));
    }

    public static string StyleOf(int door, int doors)
    {
        return string.Join(';', Screens.Select(screen =>
        {
            var (inTheRow, isLast) = PlaceOf(door, screen.Rows[doors - FewestDoors]);
            return Invariant($"--s{screen.Screen}:{RowIsWide / inTheRow};--e{screen.Screen}:{(isLast ? 1 : 0)}");
        }));
    }

    private static (int InTheRow, bool IsLast) PlaceOf(int door, string rows)
    {
        foreach (var inTheRow in rows.Select(row => row - '0'))
        {
            if (door < inTheRow) return (inTheRow, door == inTheRow - 1);
            door -= inTheRow;
        }

        throw new ArgumentOutOfRangeException(nameof(door), door, null);
    }
}
