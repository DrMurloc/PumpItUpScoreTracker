namespace ScoreTracker.Components;

[Says("Players a page can narrow to: your rivals, one community, or everybody.")]
public sealed record PlayerGroup(
    [property: Says("What the page calls it, in one word: “rivals”.")] string Id,
    [property: Says("Its name. A chart nobody from it is on is read aloud as “Rivals: nobody yet”.")] string Name);
