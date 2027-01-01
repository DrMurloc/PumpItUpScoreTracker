namespace ScoreTracker.Components;

[Says("The servers of others, at one edge of the map.")]
public sealed record MapEdge(
    [property: Says("What they are, over them where there’s room, and read aloud: “Other people’s servers”.")] string Name,
    [property: Says("The servers, from the top.")] IReadOnlyList<MapServer> Servers);
