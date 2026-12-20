using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Communities.Domain;
using ScoreTracker.PlayerProgress.Contracts.Events;

namespace ScoreTracker.Communities.Application;

internal sealed class CommunityHighlightIndexSaga : IConsumer<PlayerHighlightsStoredEvent>
{
    private readonly ICommunityHighlightRepository _highlights;
    private readonly ILogger<CommunityHighlightIndexSaga> _logger;

    public CommunityHighlightIndexSaga(ICommunityHighlightRepository highlights,
        ILogger<CommunityHighlightIndexSaga> logger)
    {
        _highlights = highlights;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PlayerHighlightsStoredEvent> context)
    {
        var message = context.Message;
        try
        {
            await _highlights.AddForUserCommunities(message.EventId, message.UserId, message.Mix,
                message.OccurredAt, context.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Community highlight indexing failed for event {EventId}", message.EventId);
        }
    }
}
