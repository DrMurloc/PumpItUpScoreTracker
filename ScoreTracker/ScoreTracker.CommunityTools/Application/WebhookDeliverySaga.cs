using System.Text.Json;
using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.CommunityTools.Application;

internal sealed class WebhookDeliverySaga : IConsumer<PlayerScoresUpdatedEvent>
{
    public const int MaxChangesPerDelivery = 100;

    private readonly IWebhookDeliveryDispatcher _dispatcher;
    private readonly ILogger<WebhookDeliverySaga> _logger;
    private readonly ToolReach _reach;
    private readonly IToolRepository _tools;
    private readonly IUserReader _users;

    public WebhookDeliverySaga(IToolRepository tools, IWebhookDeliveryDispatcher dispatcher,
        IUserReader users, ToolReach reach, ILogger<WebhookDeliverySaga> logger)
    {
        _tools = tools;
        _dispatcher = dispatcher;
        _users = users;
        _reach = reach;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PlayerScoresUpdatedEvent> context)
    {
        var message = context.Message;
        if (message.Changes.Count == 0) return;

        var toolIds = await _reach.ToolIdsReading(message.UserId, context.CancellationToken);
        if (toolIds.Count == 0) return;

        var player = await BuildPlayerBlock(message.UserId, message.Mix, context.CancellationToken);
        if (player is null) return;

        foreach (var toolId in toolIds)
        {
            var tool = await _tools.GetTool(toolId, context.CancellationToken);
            if (tool is null) continue;

            if (tool.WebhookMode is WebhookMode.None or WebhookMode.PiuGameSession) continue;
            if (!tool.CanDeliver) continue;
            if (tool.Mixes.Count > 0 && !tool.Mixes.Contains(message.Mix)) continue;

            var changes = tool.WebhookMode == WebhookMode.ScorePush
                ? message.Changes.Take(MaxChangesPerDelivery).Select(c => Map(c, message.Mix)).ToArray()
                : Array.Empty<DeliveryPayload.Change>();

            try
            {
                await _dispatcher.Dispatch(tool, player, message.SessionId, changes,
                    hasMore: tool.WebhookMode == WebhookMode.ScorePush
                             && message.Changes.Count > MaxChangesPerDelivery,
                    isTest: false, context.CancellationToken);
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Webhook dispatch failed for tool {ToolId}", toolId);
            }
        }
    }

    private async Task<DeliveryPayload.PlayerBlock?> BuildPlayerBlock(Guid userId, MixEnum mix,
        CancellationToken cancellationToken)
    {
        var user = await _users.GetUser(userId, cancellationToken);
        if (user is null) return null;

        return new DeliveryPayload.PlayerBlock(mix.ToString(), DeliveryPayload.ScoringModelOf(mix),
            userId, user.Name.ToString(), user.GameTag?.ToString());
    }

    private static DeliveryPayload.Change Map(PlayerScoresUpdatedEvent.ScoreChange change, MixEnum mix)
    {
        if (!mix.UsesLegacyScoring())
            return new DeliveryPayload.Change(change.ChartId, change.IsNewPass, change.OldScore,
                change.NewScore, null, null, change.Plate, change.IsBroken);

        return new DeliveryPayload.Change(change.ChartId, change.IsNewPass, null, null,
            LetterGrade(change.OldScore, mix), LetterGrade(change.NewScore, mix), change.Plate,
            change.IsBroken);
    }

    private static string? LetterGrade(int? score, MixEnum mix)
    {
        return score is null ? null : PhoenixScore.From(score.Value).LetterGradeFor(mix).GetName();
    }
}
