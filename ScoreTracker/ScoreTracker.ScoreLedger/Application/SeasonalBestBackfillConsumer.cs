using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts.Messages;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.Seasons.Contracts.Events;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class SeasonalBestBackfillConsumer(IScoreJournalRepository journal, SeasonalBestWriter seasonalBests,
    ILogger<SeasonalBestBackfillConsumer> logger) : IConsumer<SeasonBackfillRequestedEvent>
{
    private static readonly MixEnum[] SeasonedMixes = { MixEnum.Phoenix2 };

    public async Task Consume(ConsumeContext<SeasonBackfillRequestedEvent> context)
    {
        var e = context.Message;
        foreach (var mix in SeasonedMixes)
        {
            var userIds = await journal.GetUsersWithPlaysInWindow(mix, e.StartsAt, e.EndsAt,
                context.CancellationToken);
            var replayed = 0;
            foreach (var userId in userIds)
                try
                {
                    var plays = await journal.GetPlaysInWindow(userId, mix, e.StartsAt, e.EndsAt,
                        context.CancellationToken);
                    if (plays.Count == 0) continue;

                    await seasonalBests.WriteInto(mix, userId, e.Season,
                        plays.Select(p => new SeasonalBestWriter.Candidate(
                            new RecordedPhoenixScore(p.ChartId, p.Score, p.Plate, p.IsBroken, p.OccurredAt,
                                p.Source, p.Judgements),
                            RaisedExistingRecord: false, p.IsStageBroken)).ToArray(),
                        context.CancellationToken);
                    replayed++;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Season backfill failed for user {UserId} ({Mix}, {Season})", userId, mix,
                        e.Season);
                }

            logger.LogInformation("Backfilled {Count} of {Total} players on {Mix} for {Season}", replayed,
                userIds.Count, mix, e.Season);
        }

        await context.Publish(new RollupSeasonStatsCommand(e.Season), context.CancellationToken);
    }
}
