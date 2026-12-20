using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.Rivals.Domain;

namespace ScoreTracker.Rivals.Application;

internal sealed class OfficialPlayerLinkSaga : IConsumer<OfficialPlayerLinkedEvent>
{
    private readonly ILogger<OfficialPlayerLinkSaga> _logger;
    private readonly IRivalRepository _rivals;

    public OfficialPlayerLinkSaga(IRivalRepository rivals, ILogger<OfficialPlayerLinkSaga> logger)
    {
        _rivals = rivals;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OfficialPlayerLinkedEvent> context)
    {
        var message = context.Message;
        var promoted = await _rivals.PromoteTagToUser(message.Tag, message.UserId, context.CancellationToken);
        if (promoted > 0)
            _logger.LogInformation("Promoted {Count} rival edges from tag {Tag} to user {UserId}", promoted,
                message.Tag, message.UserId);
    }
}
