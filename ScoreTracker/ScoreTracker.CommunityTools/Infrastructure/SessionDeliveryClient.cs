using System.Text.Json;
using Microsoft.Extensions.Logging;
using ScoreTracker.CommunityTools.Application;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.CommunityTools.Infrastructure;

internal sealed class SessionDeliveryClient : ISessionDeliveryClient
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web);

    private readonly IToolActivityRepository _activity;
    private readonly IToolMakerBanRepository _bans;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly ILogger<SessionDeliveryClient> _logger;
    private readonly IToolSecretReader _secrets;
    private readonly IWebhookDeliveryClient _client;
    private readonly IToolRepository _tools;

    public SessionDeliveryClient(IToolRepository tools, IWebhookDeliveryClient client,
        IToolSecretReader secrets, IToolActivityRepository activity,
        IToolMakerBanRepository bans, IDateTimeOffsetAccessor dateTime, ILogger<SessionDeliveryClient> logger)
    {
        _bans = bans;
        _tools = tools;
        _client = client;
        _secrets = secrets;
        _activity = activity;
        _dateTime = dateTime;
        _logger = logger;
    }

    public async Task DeliverSession(Guid userId, MixEnum mix, RedactedString sid, string gameTag,
        CancellationToken cancellationToken = default)
    {
        var shares = await _tools.GetSharesForUser(userId, cancellationToken);

        foreach (var share in shares.Where(s => s.Source == ShareSource.Direct))
        {
            var tool = await _tools.GetTool(share.ToolId, cancellationToken);
            if (tool is null || tool.WebhookMode != WebhookMode.PiuGameSession) continue;
            if (!tool.CanDeliver) continue;
            if (tool.Mixes.Count > 0 && !tool.Mixes.Contains(mix)) continue;
            if (await _bans.GetBan(tool.OwnerUserId, cancellationToken) is not null) continue;

            try
            {
                await Deliver(tool, userId, mix, sid, gameTag, cancellationToken);
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Session delivery failed for tool {ToolId}", tool.Id);
            }
        }
    }

    private async Task Deliver(Tool tool, Guid userId, MixEnum mix, RedactedString sid, string gameTag,
        CancellationToken cancellationToken)
    {
        var now = _dateTime.Now;
        var deliveryId = "s-" + Guid.NewGuid().ToString("N")[..12];
        var legacy = PiuTrackerSessionShape.Applies(tool.Id);

        var body = legacy
            ? PiuTrackerSessionShape.Body(sid.Reveal())
            : JsonSerializer.Serialize(new
            {
                deliveryId,
                schemaVersion = DeliveryPayload.CurrentSchemaVersion,
                sentAt = now,
                mix = mix.ToString(),
                userId,
                gameTag,
                sid = sid.Reveal()
            }, Wire);
        var endpoint = legacy
            ? PiuTrackerSessionShape.Endpoint(tool.WebhookUrl!, gameTag)
            : tool.WebhookUrl!;

        var (headerName, headerValue) = await _secrets.GetOutboundHeader(tool.Id, cancellationToken);

        var outcome = await _client.Post(endpoint, body, deliveryId, headerName, headerValue,
            cancellationToken);

        await _activity.Record(tool.Id,
            outcome.Succeeded ? ToolActivityKind.DeliverySucceeded : ToolActivityKind.DeliveryRejected,
            now, outcome.Succeeded ? null : outcome.Reason.ToString(), cancellationToken);
    }
}
