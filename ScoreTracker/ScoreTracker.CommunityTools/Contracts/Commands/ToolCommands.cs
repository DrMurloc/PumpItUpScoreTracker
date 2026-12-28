using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.CommunityTools.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record CreateToolCommand(string Name, string? RepositoryUrl = null,
    ToolKind Kind = ToolKind.Integrated) : IRequest<Guid>;

[ExcludeFromCodeCoverage]
public sealed record UpdateToolCommand(Guid ToolId, string Name, string? Description, string? Url,
    string? RepositoryUrl = null) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record SetToolAllToolsShareCommand(Guid ToolId, bool Accepts) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record SetToolWebhookCommand(Guid ToolId, WebhookMode Mode, string? Url,
    IReadOnlyList<MixEnum> Mixes) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record SetToolOutboundHeaderCommand(Guid ToolId, string? Value) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record SetToolVerificationSecretCommand(Guid ToolId, string? Secret) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record VerifyToolWebhookCommand(Guid ToolId) : IRequest<WebhookVerificationResult>;

[ExcludeFromCodeCoverage]
public sealed record RequestToolListingCommand(Guid ToolId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record ApproveToolCommand(Guid ToolId, string Name, string? Description, string? Url,
    string? RepositoryUrl) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record RejectToolCommand(Guid ToolId, string Reason) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record DeleteToolCommand(Guid ToolId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record CreateToolApiKeyCommand(Guid ToolId, string Name, DateTimeOffset? ExpiresAt)
    : IRequest<MintedApiKey>;

[ExcludeFromCodeCoverage]
public sealed record RevokeToolApiKeyCommand(Guid ToolId, Guid KeyId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record CreateToolInviteLinkCommand(Guid ToolId) : IRequest<Guid>;

[ExcludeFromCodeCoverage]
public sealed record RevokeToolInviteLinkCommand(Guid ToolId, Guid Code) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record SetToolInviteLinkNoteCommand(Guid ToolId, Guid Code, string? Note) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record ConnectToolCommand(Guid ToolId, bool AcceptedSessionSharing = false) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record DisconnectToolCommand(Guid ToolId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record BlockToolCommand(Guid ToolId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record UnblockToolCommand(Guid ToolId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record SetShareWithAllToolsCommand(bool Share) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record SendTestDeliveryCommand(Guid ToolId, MixEnum Mix, bool UseMyLastImport,
    int SyntheticCount = 10) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record ReplayDeliveryCommand(Guid ToolId, Guid DeliveryRowId) : IRequest<bool>;

[ExcludeFromCodeCoverage]
public sealed record BanToolMakerCommand(Guid UserId, string? Notes) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record LiftToolMakerBanCommand(Guid UserId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record SetToolMakerBanNotesCommand(Guid UserId, string? Notes) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record RecordToolClickCommand(Guid ToolId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record RecordRateLimitedRequestCommand(string Credential) : IRequest<ToolKeyPrincipal?>;
