namespace ScoreTracker.Components;

[Says("Who comments are for: everyone, one community, or the reader alone.")]
public sealed record Audience(
    [property: Says("Tells it from the others.")] string Id,
    [property: Says("Its name: “Public”.")] string Name)
{
    [Says("Only the reader reads these: their notes.")]
    public bool IsNotes { get; init; }

    [Says("The reader may post there. Where they may not, a line says so in the box’s place.")]
    public bool MayPost { get; init; } = true;

    [Says("The heading it stands under when there are too many for a row: “Communities”.")]
    public string? Group { get; init; }
}
