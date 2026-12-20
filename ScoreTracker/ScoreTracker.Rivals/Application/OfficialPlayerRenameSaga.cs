using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.Rivals.Domain;

namespace ScoreTracker.Rivals.Application;

internal sealed class OfficialPlayerRenameSaga : IConsumer<OfficialPlayerRenamedEvent>
{
    private readonly ILogger<OfficialPlayerRenameSaga> _logger;
    private readonly IRivalRepository _rivals;

    public OfficialPlayerRenameSaga(IRivalRepository rivals, ILogger<OfficialPlayerRenameSaga> logger)
    {
        _rivals = rivals;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<OfficialPlayerRenamedEvent> context)
    {
        var message = context.Message;
        var renamed = await _rivals.RenameTag(message.OldTag, message.NewTag, context.CancellationToken);
        if (renamed > 0)
            _logger.LogInformation("Followed rename of {Old} to {New} across {Count} rival edges",
                message.OldTag, message.NewTag, renamed);
    }
}
