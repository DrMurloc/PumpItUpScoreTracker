namespace ScoreTracker.Components;

[Says("One line of news in a part.")]
public sealed record MapNews(
    [property: Says("How that leaves the part, and so its sign.")] Condition Condition,
    [property: Says("What happened, or what it means: “Refunds crashed 5:45 AM”.")] string Words);
