using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetLimboChartsQuery(MixEnum Mix) : IQuery<IReadOnlySet<Guid>>
{
}
