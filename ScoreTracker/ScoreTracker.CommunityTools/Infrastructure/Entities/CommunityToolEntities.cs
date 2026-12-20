using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.CommunityTools.Infrastructure.Entities;

internal sealed class ToolEntity
{
    [Key] public Guid Id { get; set; }
    public Guid OwnerUserId { get; set; }
    [Required] [MaxLength(64)] public string Name { get; set; } = string.Empty;
    [MaxLength(500)] public string? Description { get; set; }
    [MaxLength(500)] public string? Url { get; set; }

    [Required]
    [MaxLength(20)]
    public string Visibility { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Kind { get; set; } = string.Empty;

    public bool AcceptsAllToolsShare { get; set; }
    [Required] [MaxLength(20)] public string WebhookMode { get; set; } = string.Empty;
    [MaxLength(500)] public string? WebhookUrl { get; set; }

    [MaxLength(64)]
    public string? OutboundHeaderName { get; set; }

    [MaxLength(1024)]
    public string? OutboundHeaderValue { get; set; }

    [MaxLength(128)]
    public string? WebhookVerificationSecretHash { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    [MaxLength(500)] public string? RejectionReason { get; set; }

    public DateTimeOffset? WebhookUrlVerifiedAt { get; set; }

    [MaxLength(500)]
    public string? RepositoryUrl { get; set; }

    [MaxLength(100)]
    public string? RepositoryOwner { get; set; }

    public DateTimeOffset? AgreedToRulesAt { get; set; }
}

internal sealed class ToolMixSubscriptionEntity
{
    [Key] public Guid Id { get; set; }
    public Guid ToolId { get; set; }
    public Guid MixId { get; set; }
}

internal sealed class ToolInviteCodeEntity
{
    [Key] public Guid InviteCode { get; set; }
    public Guid ToolId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }

    [MaxLength(200)]
    public string? Note { get; set; }
}

internal sealed class ToolShareEntity
{
    [Key] public Guid Id { get; set; }
    public Guid ToolId { get; set; }
    public Guid UserId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Source { get; set; } = string.Empty;

    public DateTimeOffset GrantedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}

internal sealed class ToolBlockEntity
{
    [Key] public Guid Id { get; set; }
    public Guid ToolId { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset BlockedAt { get; set; }
}

internal sealed class ToolSharePreferenceEntity
{
    [Key] public Guid UserId { get; set; }
    public bool ShareWithAllTools { get; set; }
    public DateTimeOffset SetAt { get; set; }
}

internal sealed class ToolApiKeyEntity
{
    [Key] public Guid Id { get; set; }
    public Guid ToolId { get; set; }
    [Required] [MaxLength(64)] public string Name { get; set; } = string.Empty;
    [Required] [MaxLength(128)] public string KeyHash { get; set; } = string.Empty;

    [Required]
    [MaxLength(8)]
    public string Last4 { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }

    public DateTimeOffset? LastUsedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}

internal sealed class WebhookDeliveryEntity
{
    [Key] public Guid Id { get; set; }
    public Guid ToolId { get; set; }
    public Guid UserId { get; set; }
    public Guid MixId { get; set; }
    [Required] [MaxLength(20)] public string Mode { get; set; } = string.Empty;
    [Required] [MaxLength(40)] public string DeliveryId { get; set; } = string.Empty;
    public string? Body { get; set; }
    public DateTimeOffset QueuedAt { get; set; }
    public int Attempt { get; set; }
    [Required] [MaxLength(20)] public string Status { get; set; } = string.Empty;
    public int? RemoteStatusCode { get; set; }
    [MaxLength(30)] public string? FailureReason { get; set; }

    [MaxLength(500)]
    public string? RemoteBodySnippet { get; set; }

    public int? LatencyMs { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public bool IsTest { get; set; }
}

internal sealed class ToolActivityEntity
{
    [Key] public Guid Id { get; set; }
    public Guid ToolId { get; set; }
    [Required] [MaxLength(40)] public string EventType { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }

    public DateTimeOffset? WindowStart { get; set; }

    public int Count { get; set; }
    [MaxLength(200)] public string? Detail { get; set; }
}

internal sealed class ToolMakerBanEntity
{
    [Key] public Guid UserId { get; set; }
    public DateTimeOffset BannedAt { get; set; }
    public Guid BannedByUserId { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }
}
