using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record CommunityDeletedEvent(Guid CommunityId, Name CommunityName);
