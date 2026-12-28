namespace ScoreTracker.Components;

[Says("One bar of a `LevelMap`.")]
public sealed record FolderCount([property: Says("Its type is the mix’s own, and a Co-op’s level is its number of players.")] Folder Folder, [property: Says("All its charts: how tall the bar is.")] int All,
    [property: Says("Those the page’s filters leave: how far it’s filled, and the number on it.")] int Left);
