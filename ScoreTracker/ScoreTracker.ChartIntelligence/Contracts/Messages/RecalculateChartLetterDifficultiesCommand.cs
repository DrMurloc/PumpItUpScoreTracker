using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record RecalculateChartLetterDifficultiesCommand(MixEnum Mix = MixEnum.Phoenix)
{
}
