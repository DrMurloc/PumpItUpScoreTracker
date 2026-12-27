using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

[Says("One line of a ranking. A page derives its own from it, with the numbers its columns show. Board works out the mark; nobody passes “You” by hand.")]
public record BoardEntry(
    [property: Says("Name, face, flag, and whether their page is private. The same record as PlayerName’s.")] PlayerCard Player,
    [property: Says("For a score, a grade or a bubble in one of the columns.")] MixEnum Mix)
{
    [Says("Empty when they aren’t on it: a dash. Equal scores carry the same place.")]
    public int? Place { get; init; }

    [Says("Which row it is from the top. Only where more people share a place than fit on a page: then “Go to your place” finds the page.")]
    public int? Row { get; init; }

    [Says("Last week’s place. Empty: “New”. When nobody on the board has one, there’s no column for it.")]
    public int? Was { get; init; }

    [Says("A few words after the name, such as “PIU Scores”. They’re under it where it’s narrow.")]
    public string? Tag { get; init; }

    [Says("`You`, `Rival`, `Community`, `Both`, or `Country` for somebody who is neither and from the reader’s country: their flag stands after the name.")]
    public PlayerMark Mark { get; init; }

    [Says("Where a week’s score comes from: an official import, or a photo and its address. A small sign after the number, in words in the key at the foot.")]
    public ScoreProof? Proof { get; init; }

    [Says("Where they stand in each group they’re in, on a board in an `OpenBoard` that has `Groups`. While another group is picked, their row is hidden.")]
    public IReadOnlyList<PlaceIn> In { get; init; } = [];
}

[Says("Where a week’s score comes from: `ScoreProof.Imported`, or a photo.")]
public sealed record ScoreProof([property: Says("The address of the photo. An import has none.")] string? Photo)
{
    public static readonly ScoreProof Imported = new((string?)null);
}
