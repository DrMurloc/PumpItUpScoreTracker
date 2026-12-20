using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.CommunityTools.Domain;

internal interface IWebhookDeliveryRepository
{
    Task<Guid> Enqueue(Guid toolId, Guid userId, MixEnum mix, WebhookMode mode, string deliveryId,
        string? body, DateTimeOffset queuedAt, bool isTest,
        CancellationToken cancellationToken = default);

    Task RecordSuccess(Guid id, int attempt, int statusCode, int latencyMs, bool keepBody,
        CancellationToken cancellationToken = default);

    Task RecordFailure(Guid id, int attempt, WebhookFailureReason reason, int? statusCode,
        string? remoteBodySnippet, int? latencyMs, DateTimeOffset? nextAttemptAt,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WebhookDeliveryRecord>> GetDue(DateTimeOffset now, int limit,
        DateTimeOffset claimUntil, CancellationToken cancellationToken = default);

    Task<WebhookDeliveryRecord?> Get(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WebhookDeliveryRecord>> GetForTool(Guid toolId, int limit,
        CancellationToken cancellationToken = default);

    Task<WebhookDeliveryRecord?> GetLatestWithBody(Guid toolId, CancellationToken cancellationToken = default);

    Task Prune(DateTimeOffset bodiesBefore, DateTimeOffset rowsBefore,
        CancellationToken cancellationToken = default);
}
