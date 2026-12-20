using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerChartPlayCountsQuery(Guid UserId, MixEnum Mix)
    : IQuery<IReadOnlyDictionary<Guid, int>>;
