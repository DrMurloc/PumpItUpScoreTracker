using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Communities.Contracts.Messages;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Communities.Application;

internal sealed class DiscordGatewayWatchdogSaga : IConsumer<CheckDiscordGatewayCommand>
{
    public static readonly TimeSpan RestartAfter = TimeSpan.FromMinutes(5);

    private readonly IBotClient _bot;
    private readonly ILogger<DiscordGatewayWatchdogSaga> _logger;

    public DiscordGatewayWatchdogSaga(IBotClient bot, ILogger<DiscordGatewayWatchdogSaga> logger)
    {
        _bot = bot;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CheckDiscordGatewayCommand> context)
    {
        var status = _bot.Status;
        if (status.State != BotGatewayState.Disconnected || status.DisconnectedFor < RestartAfter) return;

        _logger.LogWarning("Discord gateway has been down for {Duration}; restarting the bot client",
            status.DisconnectedFor);
        try
        {
            await RestartOutsideThisRun(context.CancellationToken);
            _logger.LogInformation("Discord bot client restarted after {Duration} without a gateway",
                status.DisconnectedFor);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Discord bot client restart failed; the next check retries");
        }
    }

    private async Task RestartOutsideThisRun(CancellationToken cancellationToken)
    {
        Task restart;
        using (ExecutionContext.SuppressFlow()) restart = Task.Run(() => _bot.Restart(cancellationToken), cancellationToken);
        await restart;
    }
}
