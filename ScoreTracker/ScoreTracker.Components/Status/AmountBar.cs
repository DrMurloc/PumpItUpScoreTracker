namespace ScoreTracker.Components;

[Says("One bar: what an hour or a day added up to.")]
public sealed record AmountBar([property: Says("How much. Nothing has no bar.")] double Amount)
{
    [Says("Colors it, when it crossed a line: `Caution`, `Danger`, or `Info` for something that’s only worth seeing. Say how much it was with it, in `Figure` or in the words beside it.")]
    public Tone Tone { get; init; }

    [Says("The number over it, already written: “16”, “9.7 s”. On an hour that stands out, not on each.")]
    public string? Figure { get; init; }

    internal string HeightIn(double top) => FormattableString.Invariant($"--h:{(Amount > 0 && top > 0 ? Math.Min(1, Amount / top) : 0):0.###}");
}
