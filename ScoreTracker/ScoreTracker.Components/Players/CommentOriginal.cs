namespace ScoreTracker.Components;

[Says("What somebody wrote themselves, behind a translation of it.")]
public sealed record CommentOriginal(
    [property: Says("Their words.")] IReadOnlyList<CommentPart> Words,
    [property: Says("The language they’re in, by its own name: “한국어”.")] string Language)
{
    [Says("The code of that language, `ko`, so a screen reader says it right.")]
    public string? Tag { get; init; }
}
