namespace ScoreTracker.Web.Components.Recaps.Year2026.Groups;

public sealed record PhotoOfAFew(double Letters, double Each, IReadOnlyList<int> LinesOfNames,
    IReadOnlyList<IReadOnlyList<InAGroup>> Rows)
{
    private const int RowsAtMost = 4;
    private const double Widest = 26;
    private const double Narrowest = 5;
    private const double AroundAName = .9;
    private const double Overlap = .96;
    private const double LineHeight = 1.24;
    private const double WorthAnotherRow = 1.06;

    public static PhotoOfAFew On(PhotoScreen screen, double room, IReadOnlyList<InAGroup> people)
    {
        var letters = people.Count switch { < 4 => 3, < 8 => 2.4, _ => 2 };
        PhotoOfAFew? best = null;
        for (var count = 1; count <= Math.Min(RowsAtMost, people.Count); count++)
        {
            var inARow = (int)Math.Ceiling(people.Count / (double)count);
            var rows = people.Chunk(inARow).ToArray();
            var high = rows.Sum(row => row.Max(person => person.High) * Overlap);
            for (var each = Math.Min((screen.Wide + 1) / inARow, Widest); each > Narrowest; each -= .1)
            {
                var wide = (each - AroundAName) / screen.SmallestName;
                var lines = rows.Select(row => row.Max(person => person.LinesOfTheName(wide))).ToArray();
                if (high * each + lines.Sum() * letters * LineHeight > room) continue;

                if (best == null || each > best.Each * WorthAnotherRow) best = new PhotoOfAFew(letters, each, lines, rows);
                break;
            }
        }

        return best ?? new PhotoOfAFew(letters, Narrowest, people.Select(_ => 1).ToArray(), people.Chunk(1).ToArray());
    }
}
