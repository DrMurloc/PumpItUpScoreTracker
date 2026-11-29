using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record ProcessScoresTiersListCommand(MixEnum Mix = MixEnum.Phoenix)
{
}
