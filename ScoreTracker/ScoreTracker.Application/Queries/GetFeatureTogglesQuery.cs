using ScoreTracker.Domain.Records;

namespace ScoreTracker.Application.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetFeatureTogglesQuery : IQuery<IReadOnlyList<FeatureToggleRecord>>;
