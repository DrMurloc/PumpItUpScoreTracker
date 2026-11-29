using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record RecalculateScoringDifficultyCommand(MixEnum Mix = MixEnum.Phoenix)
{
}
