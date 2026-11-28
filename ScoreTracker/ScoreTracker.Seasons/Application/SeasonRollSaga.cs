using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Seasons.Contracts.Events;
using ScoreTracker.Seasons.Contracts.Messages;
using ScoreTracker.Seasons.Domain;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Seasons.Application;

internal sealed class SeasonRollSaga(ISeasonRepository seasons, IDateTimeOffsetAccessor dateTime,
        ILogger<SeasonRollSaga> logger)
    : IConsumer<RollSeasonCommand>, IConsumer<BackfillSeasonsCommand>
{
    public async Task Consume(ConsumeContext<RollSeasonCommand> context)
    {
        var now = dateTime.Now;
        var cancellationToken = context.CancellationToken;
        var existing = await seasons.GetAll(cancellationToken);

        var running = SeasonCalendar.QuarterAt(now);
        if (existing.All(s => s.Id != running))
        {
            var opened = Open(running);
            await seasons.Add(opened, cancellationToken);
            logger.LogInformation("Season {Season} ({Name}) opened", opened.Id, opened.Name);
            await context.Publish(new SeasonOpenedEvent(opened.Id, opened.StartsAt, opened.EndsAt), cancellationToken);
        }

        foreach (var ended in existing.Where(s => !s.IsSealed && SeasonCalendar.HasEnded(s.Id, now)))
        {
            await seasons.Seal(ended.Id, now, cancellationToken);
            logger.LogInformation("Season {Season} ({Name}) sealed", ended.Id, ended.Name);
            await context.Publish(new SeasonSealedEvent(ended.Id, now), cancellationToken);
        }
    }

    public async Task Consume(ConsumeContext<BackfillSeasonsCommand> context)
    {
        var cancellationToken = context.CancellationToken;
        var existing = (await seasons.GetAll(cancellationToken)).ToDictionary(s => s.Id);
        var running = SeasonCalendar.QuarterAt(dateTime.Now);

        for (var season = SeasonCalendar.First; season <= running; season = SeasonCalendar.Next(season))
        {
            if (!existing.TryGetValue(season, out var row))
            {
                row = Open(season);
                await seasons.Add(row, cancellationToken);
                logger.LogInformation("Season {Season} ({Name}) created by the backfill", row.Id, row.Name);
            }

            if (row.IsSealed) continue;
            await context.Publish(new SeasonBackfillRequestedEvent(row.Id, row.StartsAt, row.EndsAt),
                cancellationToken);
        }
    }

    internal static SeasonRecord Open(SeasonId season)
    {
        return new SeasonRecord(season, SeasonCalendar.NameOf(season), SeasonCalendar.StartOf(season),
            SeasonCalendar.EndOf(season), null, false);
    }
}
