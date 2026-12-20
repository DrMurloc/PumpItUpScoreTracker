using ScoreTracker.Domain.Records;

namespace ScoreTracker.Seasons.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSeasonsQuery : IQuery<IReadOnlyList<SeasonRecord>>;
