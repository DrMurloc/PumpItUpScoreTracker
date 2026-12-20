using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityMembersForViewerQuery(Name CommunityName, Guid? ViewerUserId)
    : IQuery<IReadOnlySet<Guid>?>;
