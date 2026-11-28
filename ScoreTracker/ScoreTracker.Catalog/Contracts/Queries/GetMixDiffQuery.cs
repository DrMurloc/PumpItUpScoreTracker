using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMixDiffQuery(MixEnum From, MixEnum To) : IQuery<MixDiffRecord>
{
}
