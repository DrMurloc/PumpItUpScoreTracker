using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

[Says("One mix a chart was on.")]
public sealed record TrailStop([property: Says("Which mix.")] MixEnum Mix, [property: Says("The level it had there. For a Co-op the number of players will do.")] int Level)
{
    [Says("The name it had before Exceed: the Crazy of a Crazy 9. Where nobody knows it, the chart’s type stands in.")]
    public LegacySlot? Slot { get; init; }

    [Says("The viewer’s best there, passed or broken.")]
    public ScoreEntry? Best { get; init; }
}
