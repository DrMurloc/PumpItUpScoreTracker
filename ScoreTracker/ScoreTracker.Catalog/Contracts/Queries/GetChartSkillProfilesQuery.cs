using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartSkillProfilesQuery(IReadOnlyList<Guid>? ChartIds = null)
    : IQuery<IReadOnlyList<ChartSkillProfile>>;
