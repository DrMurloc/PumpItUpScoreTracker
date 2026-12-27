namespace ScoreTracker.Components;

[Says("One session.")]
public sealed record SessionBar(
    [property: Says("Its new passes. They’re the bright part of the bar.")] int New,
    [property: Says("Its better scores, dimmer on top.")] int Better,
    [property: Says("Its name, day and passes: “Session 21, 14 Oct: 11 new passes”. It stands under the bars while they’re pulled, and it’s read aloud.")] string Words);
