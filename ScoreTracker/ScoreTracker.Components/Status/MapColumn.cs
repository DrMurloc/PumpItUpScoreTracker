namespace ScoreTracker.Components;

[Says("A column of parts.")]
public sealed record MapColumn(
    [property: Says("What they have in common, over them where there’s room: “What comes in”.")] string Name,
    [property: Says("Its parts, from the top.")] IReadOnlyList<MapPart> Parts);
