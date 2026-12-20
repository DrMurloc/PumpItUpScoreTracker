using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.CommunityTools.Domain;

[ExcludeFromCodeCoverage]
internal sealed record WebhookDeliveryRecord(
    Guid Id,
    Guid ToolId,
    Guid UserId,
    MixEnum Mix,
    WebhookMode Mode,
    string DeliveryId,
    string? Body,
    DateTimeOffset QueuedAt,
    int Attempt,
    DeliveryStatus Status,
    int? RemoteStatusCode,
    WebhookFailureReason FailureReason,
    string? RemoteBodySnippet,
    int? LatencyMs,
    DateTimeOffset? NextAttemptAt,
    bool IsTest);

internal static class WebhookRetry
{
    public const int MaxAttempts = 5;

    private static readonly TimeSpan[] Backoff =
    {
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(15),
        TimeSpan.FromMinutes(40)
    };

    public static DateTimeOffset? NextAttemptAfter(int attempt, DateTimeOffset now)
    {
        return attempt >= MaxAttempts || attempt < 1 ? null : now + Backoff[Math.Min(attempt - 1, Backoff.Length - 1)];
    }
}

internal static class WebhookRetention
{
    public static readonly TimeSpan Bodies = TimeSpan.FromDays(7);

    public static readonly TimeSpan Metadata = TimeSpan.FromDays(14);

    public static bool ShouldPersistBody(WebhookMode mode, DeliveryStatus status)
    {
        if (mode == WebhookMode.PiuGameSession) return false;

        return status is DeliveryStatus.Pending or DeliveryStatus.Failed or DeliveryStatus.Abandoned;
    }
}
