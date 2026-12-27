using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

[Says("One column of a list or a board. The page makes them once and hands them to what draws them, and to a `ColumnPicker`.")]
public sealed record Column<T>
{
    private readonly Func<T, object?>? _words;

    public Column(string title, RenderFragment<T> cell)
    {
        Title = title;
        Cell = cell;
    }

    public Column(string title, Func<T, object?> cell)
    {
        Title = title;
        _words = cell;
        Cell = item => builder => builder.AddContent(0, Written(cell(item)));
    }

    [Says("The head. It wraps, it’s never cut. When only one number is left on a `Board` there is no head: the title above says what it is.")]
    public string Title { get; }

    [Says("What to draw in a row: a Score, a Time, an icon, a PlaystyleTag. A number or a word goes in as it is: `b => b.Length`.")]
    public RenderFragment<T> Cell { get; }

    [Says("At the right, figures of one width, highest first when sorted.")]
    public bool Number { get; init; }

    [Says("What it sorts by. Without it the head can’t be pressed.")]
    public Func<T, object?>? SortKey { get; init; }

    [Says("The order in which columns leave when there’s no room. 1 goes first, 0 stays. On a `Board` 1 goes at 560 px, 2 at 480 and 3 at 416. With two steps, 2 goes at 416.")]
    public int Drop { get; init; }

    [Says("How it reads in the line under a player’s name once the column went: “{0} charts”.")]
    public string? Brief { get; init; }

    [Says("Steps back beside the number that ranks.")]
    public bool Quiet { get; init; }

    [Says("It has a badge or a name in it and needs more room, so 1 goes at 928 px.")]
    public bool Wide { get; init; }

    [Says("Only while a group is picked, such as the place among everybody: “#12 overall”. See `Groups` on OpenBoard.")]
    public bool InAGroup { get; init; }

    [Says("A “?” beside the head. Playstyle has its own.")]
    public HelpText? Help { get; init; }

    internal bool IsWords => _words != null;

    internal string? WordsOf(T item)
    {
        var words = _words == null ? PlainWords.Of(Cell(item)) : Written(_words(item));
        return string.IsNullOrEmpty(words) ? null : words;
    }

    internal bool IsEmptyFor(T item) => _words == null ? PlainWords.Of(Cell(item)) == "" : string.IsNullOrEmpty(Written(_words(item)));

    internal bool Is(string? name) => Title.Equals(name, StringComparison.OrdinalIgnoreCase);

    private static string? Written(object? value) => value switch
    {
        int or long => ((IFormattable)value).ToString("N0", CultureInfo.CurrentCulture),
        IFormattable known => known.ToString(null, CultureInfo.CurrentCulture),
        _ => value?.ToString()
    };
}
