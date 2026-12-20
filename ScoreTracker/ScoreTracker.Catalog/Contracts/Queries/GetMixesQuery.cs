using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMixesQuery : IQuery<IReadOnlyList<MixRecord>>;
