using ScoreTracker.CommunityTools.Contracts;

namespace ScoreTracker.CommunityTools.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMyToolsQuery : IQuery<IReadOnlyList<ToolRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetToolQuery(Guid ToolId) : IQuery<ToolRecord?>;

[ExcludeFromCodeCoverage]
public sealed record GetAllToolsQuery : IQuery<IReadOnlyList<ToolRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetPublicToolsQuery : IQuery<IReadOnlyList<PublicToolRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetToolsAwaitingReviewQuery : IQuery<IReadOnlyList<ToolRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetToolHealthQuery(bool WithPlayers = false) : IQuery<IReadOnlyList<ToolHealthRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetToolsInBriefQuery : IQuery<IReadOnlyList<ToolInBriefRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetMyToolConnectionsQuery : IQuery<IReadOnlyList<PlayerToolConnectionRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetToolsReadingMeQuery : IQuery<ToolsReadingMe>;

[ExcludeFromCodeCoverage]
public sealed record GetMyCommunityToolsQuery : IQuery<MyCommunityTools>;

[ExcludeFromCodeCoverage]
public sealed record GetShareWithAllToolsQuery : IQuery<bool>;

[ExcludeFromCodeCoverage]
public sealed record GetToolApiKeysQuery(Guid ToolId) : IQuery<IReadOnlyList<ApiKeyRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetToolInviteLinksQuery(Guid ToolId) : IQuery<IReadOnlyList<ToolInviteLinkRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetToolInvitePreviewQuery(Guid Code) : IQuery<ToolInvitePreview?>;

[ExcludeFromCodeCoverage]
public sealed record GetMyDiscordLinkQuery : IQuery<DiscordLinkRecord?>;

[ExcludeFromCodeCoverage]
public sealed record GetToolByApiKeyQuery(string Key) : IQuery<ToolKeyPrincipal?>;

[ExcludeFromCodeCoverage]
public sealed record GetToolReadablePlayersQuery(Guid ToolId) : IQuery<IReadOnlyList<Guid>>;

[ExcludeFromCodeCoverage]
public sealed record CanToolReadPlayerQuery(Guid ToolId, Guid UserId) : IQuery<bool>;

[ExcludeFromCodeCoverage]
public sealed record GetToolOwnerQuery(Guid ToolId) : IQuery<Guid?>;

[ExcludeFromCodeCoverage]
public sealed record GetToolActivityQuery(Guid ToolId, int Limit = 100)
    : IQuery<IReadOnlyList<ToolActivityRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetToolActivitySummaryQuery(Guid ToolId) : IQuery<ToolActivitySummary>;

[ExcludeFromCodeCoverage]
public sealed record GetToolMakerBansQuery : IQuery<IReadOnlyList<ToolMakerBanRecord>>;

[ExcludeFromCodeCoverage]
public sealed record IsToolMakerBannedQuery(Guid UserId) : IQuery<bool>;

[ExcludeFromCodeCoverage]
public sealed record GetToolCodeSamplesQuery(Guid ToolId) : IQuery<ToolCodeContext>;
