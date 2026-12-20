using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record ProcessPumbilityTierListCommand(MixEnum Mix = MixEnum.Phoenix)
{
}
