using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record RecalculateChartSimilarityCommand(MixEnum Mix = MixEnum.Phoenix)
{
}
