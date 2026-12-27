using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal sealed class BoardLook<T> where T : BoardEntry
{
    private const int ThirdStep = 3;

    private readonly IReadOnlyList<CellKind> _kinds;

    public BoardLook(IReadOnlyList<Column<T>> columns, IReadOnlyCollection<T> rows)
    {
        Columns = columns;
        Steps = columns.Any(column => column.Drop == ThirdStep) ? columns.Select(column => column.Drop).ToArray() : columns.Select(column => column.Drop == 2 ? ThirdStep : column.Drop).ToArray();
        _kinds = columns.Select(column => KindOf(column, rows)).ToArray();
        IsStill = rows.All(row => row.Was == null);
        HasProof = rows.Any(row => row.Proof != null);
    }

    public IReadOnlyList<Column<T>> Columns { get; }

    public IReadOnlyList<int> Steps { get; }

    public bool IsStill { get; }

    public bool HasProof { get; }

    public bool HasEnds { get; init; }

    public bool OpensByItself { get; init; }

    public Func<T, string?> WayTo { get; init; } = _ => null;

    public EventCallback Left { get; init; }

    public bool IsAbove { get; init; }

    public bool LeadsLarge { get; init; }

    public string Tracks => $"--cols:{Math.Max(Columns.Count, 1) + (HasEnds ? 1 : 0) + (HasProof ? 1 : 0)}" + string.Concat(new[] { (Name: "d1", Step: 1), (Name: "dm", Step: 2), (Name: "d2", Step: ThirdStep) }
        .Select(each => (each.Name, Count: Steps.Count(step => step == each.Step))).Where(each => each.Count > 0).Select(each => $";--{each.Name}:{each.Count}"));

    public CellKind Kind(int at) => _kinds[at];

    public string? Drop(int at) => Steps[at] switch
    {
        1 => "1",
        2 => "m",
        ThirdStep => "2",
        _ => null
    };

    private static CellKind KindOf(Column<T> column, IEnumerable<T> rows)
    {
        if (column.IsWords) return CellKind.Words;
        var cells = rows.Select(row => column.Cell(row)).ToArray();
        return cells.Any(InContent.StartsWith<PlaystyleTag>) ? CellKind.Playstyle : cells.Any(InContent.StartsWith<Icon>) ? CellKind.Picture : CellKind.Drawn;
    }
}

internal enum CellKind
{
    Words,
    Drawn,
    Playstyle,
    Picture
}
