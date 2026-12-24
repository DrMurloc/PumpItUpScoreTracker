using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class CountScoresConsumer(ILedgerStatsRepository stats, IDateTimeOffsetAccessor clock,
    ILogger<CountScoresConsumer> logger) : IConsumer<CountScoresCommand>
{
    public async Task Consume(ConsumeContext<CountScoresCommand> context)
    {
        var cancellationToken = context.CancellationToken;
        logger.LogInformation("Score count started");
        try
        {
            var since = GetLedgerActivityStatsHandler.WindowStart(clock.Now).ToDateTime(TimeOnly.MinValue);
            var count = await stats.Count(new DateTimeOffset(since, TimeSpan.Zero), cancellationToken);
            await stats.Keep(count, clock.Now, cancellationToken);
            logger.LogInformation("Score count finished: {Records} records and {Plays} plays in {Days} days",
                count.PhoenixRecords + count.LegacyAttempts, count.Days.Sum(d => (long)d.Count), count.Days.Count);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "Score count failed; the Welcome page keeps the last one");
            throw;
        }
    }
}
