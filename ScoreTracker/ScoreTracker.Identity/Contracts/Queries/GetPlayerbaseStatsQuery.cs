using ScoreTracker.Domain.Records;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerbaseStatsQuery : IQuery<PlayerbaseCounts>;
