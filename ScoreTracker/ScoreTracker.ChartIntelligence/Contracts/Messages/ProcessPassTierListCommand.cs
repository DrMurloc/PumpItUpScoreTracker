using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record ProcessPassTierListCommand(MixEnum Mix = MixEnum.Phoenix)
{
}
