using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

public sealed record GlowingCharts(IReadOnlySet<Guid> Rare, IReadOnlySet<Guid> Held) : IBubbleGlows
{
    public static readonly GlowingCharts None = new(new HashSet<Guid>(), new HashSet<Guid>());

    public static GlowingCharts Only(Guid chart, BubbleGlow glow) => glow switch
    {
        BubbleGlow.Rare => None with { Rare = new HashSet<Guid> { chart } },
        BubbleGlow.Held => None with { Held = new HashSet<Guid> { chart } },
        _ => None
    };

    public BubbleGlow Of(Guid chart) => Rare.Contains(chart) ? BubbleGlow.Rare : Held.Contains(chart) ? BubbleGlow.Held : BubbleGlow.None;

    public ValueTask<BubbleGlow> Of(MixEnum mix, Guid chart) => ValueTask.FromResult(Of(chart));
}
