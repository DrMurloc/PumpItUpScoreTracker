using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record RollupSeasonStatsCommand(SeasonId? Season = null)
{
}
