using System.Text.Json;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.CommunityTools.Application;

internal interface IWebhookDeliveryDispatcher
{
    Task Dispatch(Tool tool, DeliveryPayload.PlayerBlock player, Guid? sessionId,
        IReadOnlyList<DeliveryPayload.Change> changes, bool hasMore, bool isTest,
        CancellationToken cancellationToken);

    Task<bool> Attempt(Guid deliveryId, CancellationToken cancellationToken);
}

internal sealed class WebhookDeliveryDispatcher : IWebhookDeliveryDispatcher
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web);

    private readonly IWebhookDeliveryClient _client;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IWebhookDeliveryRepository _deliveries;
    private readonly IToolRepository _tools;
    private readonly IToolSecretReader _secrets;

    public WebhookDeliveryDispatcher(IWebhookDeliveryRepository deliveries, IWebhookDeliveryClient client,
        IToolRepository tools, IToolSecretReader secrets, IDateTimeOffsetAccessor dateTime)
    {
        _deliveries = deliveries;
        _client = client;
        _tools = tools;
        _secrets = secrets;
        _dateTime = dateTime;
    }

    public async Task Dispatch(Tool tool, DeliveryPayload.PlayerBlock player, Guid? sessionId,
        IReadOnlyList<DeliveryPayload.Change> changes, bool hasMore, bool isTest,
        CancellationToken cancellationToken)
    {
        if (!tool.CanDeliver) return;

        var now = _dateTime.Now;
        var deliveryId = (isTest ? "test-" : "d-") + Guid.NewGuid().ToString("N")[..12];

        var payload = new DeliveryPayload(deliveryId, DeliveryPayload.CurrentSchemaVersion, now, isTest,
            player, sessionId, changes,
            hasMore ? $"/api/v2/players/{player.UserId}/scores?mix={player.Mix}" : null);

        var body = JsonSerializer.Serialize(payload, Wire);

        var id = await _deliveries.Enqueue(tool.Id, player.UserId,
            Enum.Parse<ScoreTracker.SharedKernel.Enums.MixEnum>(player.Mix), tool.WebhookMode,
            deliveryId, body, now, isTest, cancellationToken);

        await Attempt(id, cancellationToken);
    }

    public async Task<bool> Attempt(Guid deliveryId, CancellationToken cancellationToken)
    {
        var delivery = await _deliveries.Get(deliveryId, cancellationToken);
        if (delivery?.Body is null) return false;

        var tool = await _tools.GetTool(delivery.ToolId, cancellationToken);
        if (tool is null || !tool.CanDeliver) return false;

        var (headerName, headerValue) = await _secrets.GetOutboundHeader(tool.Id, cancellationToken);
        var outcome = await _client.Post(tool.WebhookUrl!, delivery.Body, delivery.DeliveryId,
            headerName, headerValue, cancellationToken);

        if (outcome.Succeeded)
        {
            var latest = await _deliveries.GetLatestWithBody(tool.Id, cancellationToken);
            var keepBody = latest is null || latest.Id == delivery.Id;
            await _deliveries.RecordSuccess(delivery.Id, delivery.Attempt + 1,
                outcome.StatusCode ?? 200, outcome.LatencyMs, keepBody, cancellationToken);
            return true;
        }

        var attempt = delivery.Attempt + 1;
        await _deliveries.RecordFailure(delivery.Id, attempt, outcome.Reason, outcome.StatusCode,
            outcome.RemoteBodySnippet, outcome.LatencyMs,
            outcome.Retryable ? WebhookRetry.NextAttemptAfter(attempt, _dateTime.Now) : null, cancellationToken);
        return false;
    }
}

internal interface IToolSecretReader
{
    Task<(string? Name, string? Value)> GetOutboundHeader(Guid toolId,
        CancellationToken cancellationToken = default);

    Task SetOutboundHeader(Guid toolId, string? name, string? value,
        CancellationToken cancellationToken = default);

    Task<string?> GetVerificationSecretHash(Guid toolId, CancellationToken cancellationToken = default);

    Task SetVerificationSecretHash(Guid toolId, string? hash,
        CancellationToken cancellationToken = default);
}

internal interface IToolSecretProtector
{
    Task<string> Protect(Guid toolId, string plaintext, CancellationToken cancellationToken = default);

    Task<string?> Unprotect(Guid toolId, string? ciphertext, CancellationToken cancellationToken = default);
}
