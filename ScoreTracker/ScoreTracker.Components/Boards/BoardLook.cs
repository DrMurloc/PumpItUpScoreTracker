using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal sealed class BoardLook<T> where T : BoardEntry
{
    private const int ThirdStep = 3;

    private readonly IReadOnlyList<CellKind> _kinds;

    private readonly IReadOnlyCollection<T> _rows;

    public BoardLook(IReadOnlyList<Column<T>> columns, IReadOnlyCollection<T> rows, PlayerGroups? groups = null)
    {
        _rows = rows;
        Groups = groups;
        Columns = columns;
        Steps = columns.Any(column => column.Drop == ThirdStep) ? columns.Select(column => column.Drop).ToArray() : columns.Select(column => column.Drop == 2 ? ThirdStep : column.Drop).ToArray();
        _kinds = columns.Select(column => KindOf(column, rows)).ToArray();
        IsStill = rows.All(row => row.Was == null);
        HasProof = rows.Any(row => row.Proof != null);
    }

    public PlayerGroups? Groups { get; }

    public IReadOnlyList<Column<T>> Columns { get; }

    public IReadOnlyList<int> Steps { get; }

    public bool IsStill { get; }

    public bool HasProof { get; }

    public bool HasEnds { get; init; }

    public bool OpensByItself { get; init; }

    public Func<T, string?> WayTo { get; init; } = _ => null;

    public Func<T, EventCallback?> GoTo { get; init; } = _ => null;

    public EventCallback Left { get; init; }

    public bool IsAbove { get; init; }

    public bool LeadsLarge { get; init; }

    public FirstRows<T>? First { get; init; }

    public string TracksIn(PlayerGroup? group)
    {
        var steps = ColumnsIn(IsNarrowed(group)).Select(at => Steps[at]).ToArray();
        return $"--cols:{Math.Max(steps.Length, 1) + (HasEnds ? 1 : 0) + (HasProofIn(group) ? 1 : 0)}" + string.Concat(new[] { (Name: "d1", Step: 1), (Name: "dm", Step: 2), (Name: "d2", Step: ThirdStep) }
            .Select(each => (each.Name, Count: steps.Count(step => step == each.Step))).Where(each => each.Count > 0).Select(each => $";--{each.Name}:{each.Count}"));
    }

    public bool IsNarrowed(PlayerGroup? group) => group != null && group != Groups?.Everybody;

    public IEnumerable<int> ColumnsIn(bool isNarrowed) => Enumerable.Range(0, Columns.Count).Where(at => isNarrowed || !Columns[at].InAGroup);

    public bool HasProofIn(PlayerGroup? group) => _rows.Any(row => row.Proof != null && IsIn(row, group));

    public bool IsIn(T row, PlayerGroup? group) => group == null || Groups?.Has(row, group) != false;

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
