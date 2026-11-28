using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityCoOpCompletionQuery(Name CommunityName, MixEnum Mix)
    : IQuery<IReadOnlyDictionary<Guid, double>>;
