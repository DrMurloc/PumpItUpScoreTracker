using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Components;

[Says("Somebody’s best score from before a board began.")]
public sealed record EarlierScore(
    [property: Says("Whose it is.")] PlayerCard Player,
    [property: Says("The number. Its grade stands beside it.")] PhoenixScore Score,
    [property: Says("When it was set. It’s written as a day.")] DateTimeOffset On)
{
    [Says("`You`, `Rival`, `Community`, `Both` or `Country`, as in a board’s row.")]
    public PlayerMark Mark { get; init; }
}
