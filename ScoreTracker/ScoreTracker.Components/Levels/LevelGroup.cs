namespace ScoreTracker.Components;

[Says("What another group of the page asks for.")]
public sealed record LevelGroup([property: Says("Its folders. On the map they’re dashed.")] IReadOnlySet<Folder> Levels, [property: Says("Its number of cards, once over the middle of them.")] int Cards);
