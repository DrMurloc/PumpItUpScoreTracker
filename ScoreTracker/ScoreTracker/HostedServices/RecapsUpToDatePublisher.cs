using MassTransit;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Messages;

namespace ScoreTracker.Web.HostedServices;

public sealed class RecapsUpToDatePublisher(IBus bus, IDateTimeOffsetAccessor dateTime, IConfiguration configuration,
        ILogger<RecapsUpToDatePublisher> logger)
    : BackgroundService
{
    private static readonly TimeSpan AfterTheStart = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan LongestWait = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (configuration["PreventRecurringJobs"] == "true") return;

        try
        {
            await PublishAt(dateTime.Now + AfterTheStart, stoppingToken);
            foreach (var edition in RecapEditions.All.Where(edition => !edition.IsFinalAt(dateTime.Now)).OrderBy(edition => edition.FinalFrom))
                await PublishAt(edition.FinalFrom, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception e)
        {
            logger.LogError(e, "Could not ask for the recaps to be brought up to date");
        }
    }

    private async Task PublishAt(DateTimeOffset moment, CancellationToken stoppingToken)
    {
        while (moment - dateTime.Now is { } wait && wait > TimeSpan.Zero)
            await Task.Delay(wait < LongestWait ? wait : LongestWait, stoppingToken);
        await bus.Publish(new BringRecapsUpToDateCommand(), stoppingToken);
    }
}
