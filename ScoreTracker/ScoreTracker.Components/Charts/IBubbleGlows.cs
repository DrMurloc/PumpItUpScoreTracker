using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

public interface IBubbleGlows
{
    ValueTask<BubbleGlow> Of(MixEnum mix, Guid chart);
}
