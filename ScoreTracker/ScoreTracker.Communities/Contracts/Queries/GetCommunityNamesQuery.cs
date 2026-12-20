using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityNamesQuery(IReadOnlyCollection<Guid> CommunityIds)
    : IQuery<IReadOnlyDictionary<Guid, Name>>;
