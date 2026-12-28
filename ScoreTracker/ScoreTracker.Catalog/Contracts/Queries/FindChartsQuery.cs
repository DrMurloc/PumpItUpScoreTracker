using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record FindChartsQuery(MixEnum Mix, string Filter, Guid? UserId) : IQuery<FoundCharts>;
