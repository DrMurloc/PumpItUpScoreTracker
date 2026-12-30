using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetScoreWorthsQuery(Guid UserId, Guid ChartId, MixEnum Mix, IReadOnlyCollection<PhoenixScore> Scores)
    : IQuery<ScoreWorths>;
