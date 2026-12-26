using System.Text;
using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Set;

public sealed class Hall
{
    public const int Faces = 60;
    public const int SeatsWithADoor = 11;

    private const double Between = 1.13;
    private const int RowsThatStayWhereTheyAre = 3;

    private static readonly IReadOnlyList<(string? Screen, HallScreen Of, string? Besides)> Screens =
    [
        ("(min-aspect-ratio:3/4) and (max-aspect-ratio:5/4)", new(36.7, 53.6, 9.5, .865, [3, 4], 7), null),
        ("(max-aspect-ratio:3/4)", new(39, 33, 7.2, .82, [3, 4], 7), null),
        ("(min-aspect-ratio:3/5) and (max-aspect-ratio:3/4)", new(55.6, 32.4, 7.4, .82, [5, 4], 9), null),
        ("(min-aspect-ratio:5/4)", new(72, 56, 10.4, .86, [5, 6], 11), null),
        ("(min-aspect-ratio:5/4) and (max-height:559px)", new(45, 32.8, 7.2, .83, [3, 4], 7),
            ".set :is([data-q=\"7\"],[data-q=\"8\"],[data-q=\"9\"],[data-q=\"10\"])>b{display:none}")
    ];

    private readonly IReadOnlyList<IReadOnlyList<HallRow>> _screens;

    public Hall(int seats, int inTheLight)
    {
        _screens = Screens.Select(screen => screen.Of.RowsFor(Math.Max(Faces, seats), Math.Max(1, inTheLight))).ToArray();
        Rows = _screens.Max(rows => rows.Count);
        Styles = string.Concat(Screens.Select((screen, i) =>
            $"@media {screen.Screen}{{{StylesOf(_screens[i], screen.Of.Named, inTheLight)}{screen.Besides}}}"));
    }

    public int Rows { get; }

    public string Styles { get; }

    private static string StylesOf(IReadOnlyList<HallRow> rows, int named, int inTheLight)
    {
        var styles = new StringBuilder();
        foreach (var row in rows)
        {
            styles.Append(Invariant($".set .r:nth-child({row.Turn + 1}){{--r:{row.Turn};--f:{row.InFront};--c:{row.Seats};--d:{row.HeadShare:0.00};"))
                .Append(Invariant($"--y:{row.TopShare:0.00};--l:{row.Long:0.00}"));
            var lit = Math.Clamp(inTheLight - row.InFront, 0, row.Seats);
            if (lit < row.Seats)
            {
                var from = (row.Seats - lit) / 2;
                styles.Append(Invariant($";--k:{lit};--z:{from};--ka:{lit};--za:{from}"));
            }

            styles.Append('}');
        }

        styles.Append(Invariant($".set .r:nth-child(n+{rows.Count + 1}){{display:none}}"));
        foreach (var (seat, i) in rows.SelectMany(row => row.EverySeat()).Take(Faces).Select((seat, i) => (seat, i)))
            styles.Append(Invariant($".set [data-q=\"{i}\"]{{--x:{seat.Across:0.00};--y:{seat.Row.MiddleShare:0.00};--d:{seat.Row.HeadShare:0.00};"))
                .Append(Invariant($"--p:{100d / seat.Row.Seats:0.0};--r:{seat.Row.Turn}}}"));
        return styles.Append(".set :is(").AppendJoin(',', Enumerable.Range(0, named).Select(i => $"[data-q=\"{i}\"]"))
            .Append(")>b{display:-webkit-box}").ToString();
    }

    private sealed record HallScreen(double Wide, double High, double Biggest, double Smaller, int[] InFront, int Named)
    {
        public IReadOnlyList<HallRow> RowsFor(int seats, int inTheLight)
        {
            var rows = new List<HallRow>();
            var (head, middle, before) = (Biggest, High - Biggest * .98, 0);
            while (before < seats)
            {
                var here = rows.Count < InFront.Length
                    ? InFront[rows.Count]
                    : (int)Math.Round(Wide / (head * Between), MidpointRounding.AwayFromZero);
                rows.Add(new HallRow(rows.Count, before, here, head, middle, Wide, High));
                before += here;
                middle -= head * (rows.Count > 1 ? .6 : .96);
                head = Math.Max(Wide / 78, head * Smaller);
            }

            var highest = (rows.Find(row => row.InFront + row.Seats >= inTheLight) ?? rows[^1]).Middle;
            var foot = rows[RowsThatStayWhereTheyAre - 1].Middle;
            return highest >= foot
                ? rows
                : rows.Select(row => row.Turn < RowsThatStayWhereTheyAre
                    ? row
                    : row with { Middle = foot - (foot - row.Middle) * (foot - .4) / (foot - highest) }).ToArray();
        }
    }

    private sealed record HallRow(int Turn, int InFront, int Seats, double Head, double Middle, double Wide, double High)
    {
        public double HeadShare => Head / Wide * 100;

        public double TopShare => (Middle - Head * .52) / High * 100;

        public double MiddleShare => Middle / High * 100;

        public double Long => Math.Max(2.4, Math.Min(9, (High - Middle) / Head + .6));

        public IEnumerable<(HallRow Row, double Across)> EverySeat()
        {
            return Enumerable.Range(0, Seats).Select(i =>
            {
                var away = (i + 1) / 2 * (i % 2 == 1 ? 1 : -1);
                var column = Seats % 2 == 1 ? (Seats - 1) / 2 - away : Seats / 2 - 1 + away;
                return (this, (column + .5) / Seats * 100);
            });
        }
    }
}
