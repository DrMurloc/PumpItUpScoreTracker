namespace ScoreTracker.Components;

[Says("One chart somebody passed.")]
public sealed record TowerLight(
    [property: Says("The session that passed it for the first time, counted from 0.")] int Session,
    [property: Says("Which one of that session’s new passes it was, in all its towers together, from 0. The large ones go on in that order.")] int Turn)
{
    [Says("The later sessions that brought it a better score. It shines while one of them is looked at.")]
    public IReadOnlyList<int> Better { get; init; } = [];
}
