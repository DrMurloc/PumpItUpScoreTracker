using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

[Says("One row of a list: what a press writes, and what it means.")]
public sealed record FilterOffer([property: Says("Its own in this list, and the same for the same row in the next answer.")] string Id, [property: Says("What will stand in the filter.")] IReadOnlyList<FilterPiece> Main)
{
    [Says("A field’s example value: `'Remix'`.")]
    public string? Sample { get; init; }

    [Says("A field’s name in the reader’s language: “Song type”.")]
    public string? Name { get; init; }

    [Says("What it holds or means.")]
    public string? Says { get; init; }

    [Says("A field’s group: “Song”.")]
    public string? Group { get; init; }

    [Says("The other word that brought it up.")]
    public IReadOnlyList<FilterPiece> Found { get; init; } = [];

    [Says("How many charts there would be after a press that finishes something.")]
    public int? Count { get; init; }

    [Says("Dimmed: no chart, or not from here. A press still counts.")]
    public bool LeadsNowhere { get; init; }

    [Says("In a list that takes several, whether it’s in: yes or no for each row. Where one is picked, only the one that stands there says yes.")]
    public bool? IsTicked { get; init; }

    [Says("The side of a level, for its color.")]
    public ChartTypeCategory? Side { get; init; }

    [Says("A side whatever the level: the wide key at the head of its levels, in place of their title.")]
    public bool IsWholeSide { get; init; }

    [Says("For its jacket.")]
    public Song? Song { get; init; }

    [Says("A sign’s own place, from 0, so it’s always found there.")]
    public (int Column, int Row)? Place { get; init; }

    [Says("Ready to press: a filter among the fields, with `Says` as its words, or a whole answer among the signs.")]
    public bool IsLarge { get; init; }

    [Says("All of the text after a press. Without it a row takes none.")]
    public FilterText? Takes { get; init; }

    [Says("`GoesOn` to what comes next, `IsDone`, or `Stays`: the list asks again for the word at the caret.")]
    public FilterThen Then { get; init; }

    [Says("In place of writing: the list of all fields, or the `Guide`.")]
    public FilterOpens Opens { get; init; }

    internal bool IsAField => Sample != null;

    internal bool IsAWay => Opens != FilterOpens.Nothing;
}
