using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Groups;

public static class TowerSizes
{
    private const double PeopleAreAsWide = .6;
    private const double HalfAPerson = PeopleAreAsWide / 2;
    private const double SmallestOnAWideScreen = 1.2;

    public static string Of(IReadOnlyList<(int People, double Name)> kinds, int linesOfWords, bool hasALongTitle)
    {
        var broadest = kinds.Max(kind => kind.People);
        var upright = Math.Min(3.8, Math.Min(((hasALongTitle ? 31.8 : 36.4) - Math.Max(0, linesOfWords - 2) * 2.4) / kinds.Count,
            22d / broadest / PeopleAreAsWide));
        var flat = Math.Min(4.6, Math.Min(37.8 / kinds.Count, 25d / broadest / PeopleAreAsWide));
        var uprightLeft = Math.Min(37.8 - broadest * upright * HalfAPerson,
            Math.Max(26, kinds.Max(kind => 2.2 + kind.Name * 1.7 + kind.People * upright * HalfAPerson))) - 19.5;
        var flatLeft = Math.Min(12.9, kinds.Min(kind => 34.4 - kind.Name * 1.8 - kind.People * flat * HalfAPerson)) - 18.3;
        return Invariant($"--hp:{upright:0.00}rem;--hq:{flat:0.00}rem;--sp:{uprightLeft:0.0}rem;--sq:{flatLeft:0.0}rem;")
            + Invariant($"--fw:{SideBySide(kinds, 47):0.00}rem;--fx:{SideBySide(kinds, 72):0.00}rem");
    }

    private static double SideBySide(IReadOnlyList<(int People, double Name)> kinds, double wide)
    {
        for (var person = 4.6; person > SmallestOnAWideScreen; person -= .05)
            if (RowsOf(kinds, person, wide) * (person / PeopleAreAsWide + 3) <= 34)
                return person;

        return SmallestOnAWideScreen;
    }

    private static int RowsOf(IEnumerable<(int People, double Name)> kinds, double person, double wide)
    {
        var rows = 1;
        var used = 0d;
        foreach (var width in kinds.Select(kind => Math.Max(kind.People * person, kind.Name * 1.9) + 2.4))
        {
            if (used > 0 && used + width > wide + 2.4)
            {
                rows++;
                used = 0;
            }

            used += width;
        }

        return rows;
    }
}
