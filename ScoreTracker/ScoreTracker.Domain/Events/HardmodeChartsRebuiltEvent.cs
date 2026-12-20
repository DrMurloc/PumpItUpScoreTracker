using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Events
{
    [ExcludeFromCodeCoverage]
    public sealed record HardmodeChartsRebuiltEvent(MixEnum Mix, int QualifyingCharts, int PoolsCounted);
}
