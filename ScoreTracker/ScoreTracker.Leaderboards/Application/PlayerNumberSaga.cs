using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts.Messages;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Application;

internal sealed class PlayerNumberSaga(
        IStoredScoreReader storedScores,
        IPlayerNumberRepository numbers,
        IChartRepository charts,
        IDailyStepReader dailySteps,
        IMediator mediator,
        BusyPlayers busyPlayers,
        IMessageScheduler scheduler,
        IDateTimeOffsetAccessor dateTime,
        ILogger<PlayerNumberSaga> logger)
    : IConsumer<StoredScoresChangedEvent>,
        IConsumer<PlayerNumberSaga.CountOnceQuietCommand>,
        IConsumer<RebuildLeaderboardsCommand>
{
    private static readonly TimeSpan QuietTime = TimeSpan.FromSeconds(30);

    private static readonly MixEnum[] Mixes = Enum.GetValues<MixEnum>().Where(m => m.HasPumbility()).ToArray();

    public sealed record CountOnceQuietCommand(Guid UserId, MixEnum Mix);

    public async Task Consume(ConsumeContext<StoredScoresChangedEvent> context)
    {
        var (userId, mix) = context.Message;
        if (!Mixes.Contains(mix)) return;

        var quietAt = dateTime.Now + QuietTime;
        if (busyPlayers.StartWaiting(userId, mix, quietAt))
            await CountAt(quietAt, userId, mix, context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<CountOnceQuietCommand> context)
    {
        var (userId, mix) = context.Message;
        if (!busyPlayers.TryStopWaiting(userId, mix, dateTime.Now, out var quietAt))
        {
            await CountAt(quietAt, userId, mix, context.CancellationToken);
            return;
        }

        await Count(await FactsOf(mix, context.CancellationToken), userId, context.CancellationToken);
        await CountChartFirsts(mix, context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<RebuildLeaderboardsCommand> context)
    {
        var cancellationToken = context.CancellationToken;
        foreach (var mix in Mixes)
        {
            var facts = await FactsOf(mix, cancellationToken);
            var players = (await storedScores.GetPlayers(mix, cancellationToken))
                .Union(await numbers.GetPlayers(mix, cancellationToken))
                .ToArray();
            var counted = 0;
            foreach (var userId in players)
                try
                {
                    await Count(facts, userId, cancellationToken);
                    counted++;
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "Working out the numbers of {UserId} on {Mix} failed", userId, mix);
                }

            logger.LogInformation("Worked out the numbers of {Counted} of {Total} players on {Mix}", counted,
                players.Length, mix);

            try
            {
                await CountChartFirsts(mix, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Counting who is first on each chart of {Mix} failed", mix);
            }
        }
    }

    private Task CountAt(DateTimeOffset quietAt, Guid userId, MixEnum mix, CancellationToken cancellationToken)
    {
        return scheduler.SchedulePublish(quietAt.UtcDateTime, new CountOnceQuietCommand(userId, mix),
            cancellationToken);
    }

    private async Task Count(MixFacts facts, Guid userId, CancellationToken cancellationToken)
    {
        var stored = await storedScores.GetStoredScores(facts.Mix, userId, cancellationToken);
        await numbers.Save(facts.Mix, userId, PlayerNumbers.WorkOut(stored, facts), cancellationToken);
    }

    private async Task CountChartFirsts(MixEnum mix, CancellationToken cancellationToken)
    {
        if (!PlayerNumberKind.ChartFirsts.IsOn(mix)) return;

        var players = await storedScores.GetChartFirsts(mix, cancellationToken);
        await numbers.SaveForEveryone(mix, PlayerNumbers.OfChartFirsts(players), cancellationToken);
    }

    private async Task<MixFacts> FactsOf(MixEnum mix, CancellationToken cancellationToken)
    {
        return new MixFacts(mix, await charts.GetCharts(mix, cancellationToken: cancellationToken),
            (await mediator.Send(new GetHoldTickProfileQuery(mix), cancellationToken)).Charts,
            await dailySteps.GetLimboDays(mix, cancellationToken));
    }
}
