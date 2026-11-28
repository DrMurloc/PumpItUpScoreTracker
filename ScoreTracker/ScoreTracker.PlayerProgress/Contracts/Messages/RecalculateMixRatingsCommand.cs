using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record RecalculateMixRatingsCommand(MixEnum Mix)
{
}
