namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityInvitePreviewQuery(Guid InviteCode) : IQuery<CommunityInvitePreviewRecord?>;
