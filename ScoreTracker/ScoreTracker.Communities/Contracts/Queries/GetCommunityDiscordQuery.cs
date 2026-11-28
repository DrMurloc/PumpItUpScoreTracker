using ScoreTracker.Communities.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityDiscordQuery(Name CommunityName) : IQuery<CommunityDiscordView>;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityDiscordRolesQuery(Name CommunityName)
    : IQuery<IReadOnlyList<BotGuildRole>>;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityDiscordPreviewQuery(Name CommunityName)
    : IQuery<IReadOnlyList<DiscordRoleChangeRecord>>;
