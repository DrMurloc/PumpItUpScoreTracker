using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

public static class GlowWords
{
    internal static ValueTask<BubbleGlow> OfAsync(this IBubbleGlows? glows, Chart chart, MixEnum mix) =>
        mix.HasHardmode() && glows != null ? glows.Of(mix, chart.Id) : ValueTask.FromResult(BubbleGlow.None);

    public static string? Reason(this BubbleGlow glow, IStringLocalizer l) => glow switch
    {
        BubbleGlow.Rare => l["Almost nobody holds this in a PUMBILITY top 50 — one of this week's Hardmode charts."],
        BubbleGlow.Held => l["One of the most-held charts in this folder's PUMBILITY top 50s."],
        _ => null
    };
}
