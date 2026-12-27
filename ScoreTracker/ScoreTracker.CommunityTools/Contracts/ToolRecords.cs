using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.CommunityTools.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ToolRecord(
    Guid Id,
    Guid OwnerUserId,
    string OwnerName,
    string Name,
    string? Description,
    string? Url,
    ToolVisibility Visibility,
    bool AcceptsAllToolsShare,
    WebhookMode WebhookMode,
    string? WebhookUrl,
    IReadOnlyList<MixEnum> Mixes,
    int ConnectedPlayers,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ApprovedAt,
    string? RejectionReason,
    DateTimeOffset? WebhookUrlVerifiedAt,
    string? OutboundHeaderName,
    bool HasOutboundHeaderValue,
    bool HasVerificationSecret,
    string? RepositoryUrl,
    string? RepositoryOwner,
    DateTimeOffset? AgreedToRulesAt,
    bool CanTakePlayers,
    string? MakerDiscordId,
    string? MakerDiscordHandle,
    ToolKind Kind,
    bool HasKeys,
    bool WebhookConfigured);

[ExcludeFromCodeCoverage]
public sealed record DiscordLinkRecord(string DiscordId, string? Handle);

[ExcludeFromCodeCoverage]
public sealed record PublicToolRecord(
    Guid Id,
    string Name,
    string? Description,
    string? Url,
    string OwnerName,
    bool RequiresPiuGameSession,
    int ConnectedPlayers,
    DateTimeOffset? ApprovedAt,
    string? RepositoryUrl,
    ToolKind Kind);

[ExcludeFromCodeCoverage]
public sealed record PlayerToolConnectionRecord(
    Guid ToolId,
    string Name,
    string? Description,
    string OwnerName,
    ShareSource Source,
    bool RequiresPiuGameSession,
    DateTimeOffset GrantedAt);

[ExcludeFromCodeCoverage]
public sealed record ToolsReadingMe(bool SharesWithAllTools, IReadOnlyList<ToolReadingMe> Tools);

[ExcludeFromCodeCoverage]
public sealed record ToolReadingMe(string Name, bool IsConnectedByMe);

[ExcludeFromCodeCoverage]
public sealed record MyCommunityTools(
    bool SharesWithAllTools,
    IReadOnlyList<ToolOnMyPage> ReadingMe,
    IReadOnlyList<ToolOnMyPage> Others,
    int MadeByMe,
    int AwaitingReview);

[ExcludeFromCodeCoverage]
public sealed record ToolOnMyPage(
    Guid Id,
    string Name,
    string MakerName,
    bool RequiresPiuGameSession,
    ToolListing? Listing)
{
    public DateTimeOffset? ConnectedAt { get; init; }

    public int? Players { get; init; }

    public bool IsMine { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record ToolListing(
    ToolKind Kind,
    string? Description,
    string? Url,
    string? RepositoryUrl);

[ExcludeFromCodeCoverage]
public sealed record ApiKeyRecord(
    Guid Id,
    string Name,
    string Last4,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? LastUsedAt,
    bool IsRevoked)
{
    public bool IsExpired(DateTimeOffset now)
    {
        return ExpiresAt is not null && ExpiresAt <= now;
    }

    public bool IsExpiringSoon(DateTimeOffset now)
    {
        return ExpiresAt is not null && !IsRevoked && ExpiresAt > now && ExpiresAt <= now.AddDays(14);
    }
}

[ExcludeFromCodeCoverage]
public sealed record MintedApiKey(Guid Id, string Key, DateTimeOffset? ExpiresAt);

[ExcludeFromCodeCoverage]
public sealed record ToolKeyPrincipal(Guid ToolId, string KeyName);

public static class WebhookContract
{
    public const string OutboundHeader = "X-PIU-Scores-Token";

    public const string DeliveryIdHeader = "X-PIU-Delivery-Id";
}

public static class WebhookVerificationSecret
{
    public const string Prefix = "vfy_";

    public static string New()
    {
        return Prefix + Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator
            .GetBytes(24)).ToLowerInvariant();
    }
}

[ExcludeFromCodeCoverage]
public sealed record ToolInviteLinkRecord(Guid Code, string? Note, DateTimeOffset CreatedAt);

[ExcludeFromCodeCoverage]
public sealed record ToolInvitePreview(
    Guid ToolId,
    string Name,
    string? Description,
    string? Url,
    string OwnerName,
    bool IsPublic,
    bool RequiresPiuGameSession,
    int ConnectedPlayers,
    string? RepositoryUrl,
    ToolKind Kind,
    bool CanTakePlayers);

[ExcludeFromCodeCoverage]
public sealed record ToolMakerBanRecord(Guid UserId, string UserName, DateTimeOffset BannedAt,
    string? Notes);

[ExcludeFromCodeCoverage]
public sealed record ToolCodeContext(
    string KeyTail,
    string? WebhookUrl,
    string? OutboundHeaderName,
    IReadOnlyList<MixEnum> Mixes);

[ExcludeFromCodeCoverage]
public sealed record WebhookVerificationResult(bool Verified, string? Reason, int? StatusCode,
    string? ResponseSnippet);
