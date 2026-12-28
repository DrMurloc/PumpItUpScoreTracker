namespace ScoreTracker.Components;

[Says("The list under the field.")]
public sealed record FilterOffers([property: Says("`Fields` where a condition starts, one under the other as `Rows`, `Signs` each in its place, `Chips` for many values, or `Levels` as a grid.")] FilterShape Shape,
    [property: Says("Its rows, in groups.")] IReadOnlyList<OfferGroup> Groups)
{
    [Says("What it’s about: the field’s name. Over `Fields` it’s small, like a group’s title.")]
    public IReadOnlyList<FilterPiece> Head { get; init; } = [];

    [Says("The quiet line beside it.")]
    public IReadOnlyList<FilterPiece> Hint { get; init; } = [];

    [Says("The `Id` of the row that Enter takes. With none, Enter runs the filter.")]
    public string? Lit { get; init; }

    [Says("After a press on a word: the places of its condition’s pieces, a button each.")]
    public IReadOnlyList<FilterPlace> Parts { get; init; } = [];

    [Says("The one of them the list is about.")]
    public FilterPlace? Part { get; init; }

    [Says("The filter without the condition. Its `Words` are what the field says afterwards.")]
    public FilterMend? Without { get; init; }

    internal IEnumerable<FilterOffer> Offers => Groups.SelectMany(group => group.Offers);
}
