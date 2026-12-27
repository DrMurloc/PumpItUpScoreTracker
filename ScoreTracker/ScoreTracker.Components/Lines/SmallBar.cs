namespace ScoreTracker.Components;

[Says("One day.")]
public sealed record SmallBar([property: Says("How many worked.")] int Worked, [property: Says("How many failed. They stand on top, in red.")] int Failed = 0)
{
    [Says("Nobody knows this day’s numbers, or not all of them. It’s fainter than a day with none.")]
    public bool Unknown { get; init; }
}
