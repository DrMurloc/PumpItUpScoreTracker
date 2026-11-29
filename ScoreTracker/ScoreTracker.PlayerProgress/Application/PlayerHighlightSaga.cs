using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.PlayerProgress.Contracts.Events;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class PlayerHighlightSaga : IConsumer<ScoreHighlightsCapturedEvent>
{
    private readonly IPlayerHighlightCapturer _capturer;
    private readonly ILogger<PlayerHighlightSaga> _logger;

    public PlayerHighlightSaga(IPlayerHighlightCapturer capturer, ILogger<PlayerHighlightSaga> logger)
    {
        _capturer = capturer;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ScoreHighlightsCapturedEvent> context)
    {
        try
        {
            await _capturer.Capture(context.Message, context.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Player highlight capture failed for user {UserId} on {Mix}",
                context.Message.UserId, context.Message.Mix);
        }
    }
}
