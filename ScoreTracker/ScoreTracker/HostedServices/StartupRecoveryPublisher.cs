using MassTransit;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts.Messages;

namespace ScoreTracker.Web.HostedServices;

public sealed class StartupRecoveryPublisher : BackgroundService
{
    private static readonly TimeSpan Delay = TimeSpan.FromMinutes(3);

    private readonly IBus _bus;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly ILogger<StartupRecoveryPublisher> _logger;
    private DateTimeOffset _bootedAt;

    public StartupRecoveryPublisher(IBus bus, IDateTimeOffsetAccessor dateTime,
        ILogger<StartupRecoveryPublisher> logger)
    {
        _bus = bus;
        _dateTime = dateTime;
        _logger = logger;
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _bootedAt = _dateTime.Now;
        return base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(Delay, stoppingToken);
            await _bus.Publish(new RecoverInterruptedImportsCommand(_bootedAt), stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Could not publish the startup import-recovery pass");
        }
    }
}
