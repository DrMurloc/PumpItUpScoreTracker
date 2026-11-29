using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMixVersionsQuery(MixEnum Mix) : IQuery<IReadOnlyList<MixVersionRecord>>;
