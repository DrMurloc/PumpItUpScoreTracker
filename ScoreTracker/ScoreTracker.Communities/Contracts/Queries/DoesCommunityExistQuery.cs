using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record DoesCommunityExistQuery(Name CommunityName) : IQuery<bool>;
