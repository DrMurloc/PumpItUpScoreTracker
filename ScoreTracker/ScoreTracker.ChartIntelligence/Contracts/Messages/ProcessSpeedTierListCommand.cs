using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record ProcessSpeedTierListCommand(MixEnum Mix = MixEnum.Phoenix)
{
}
