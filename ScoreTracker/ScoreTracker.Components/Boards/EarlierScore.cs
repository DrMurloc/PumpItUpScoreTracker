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

    [Says("With `Groups` on EarlierScores: the `Id` of each group it shows in, everybody among them, and its mark there, without the group’s own sign.")]
    public IReadOnlyDictionary<string, PlayerMark> In { get; init; } = new Dictionary<string, PlayerMark>();
}
