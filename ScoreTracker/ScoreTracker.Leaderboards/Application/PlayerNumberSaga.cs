using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts.Messages;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Application;

internal sealed class PlayerNumberSaga(
        IStoredScoreReader storedScores,
        IScoreReader scores,
        IChallengeEntryReader entries,
        IPlayerNumberRepository numbers,
        MondayKeeper mondays,
        IChartRepository charts,
        IDailyStepReader dailySteps,
        IMediator mediator,
        BusyPlayers busyPlayers,
        IMessageScheduler scheduler,
        IDateTimeOffsetAccessor dateTime,
        ILogger<PlayerNumberSaga> logger)
    : IConsumer<StoredScoresChangedEvent>,
        IConsumer<ChallengeEntriesChangedEvent>,
        IConsumer<PlayerNumberSaga.CountOnceQuietCommand>,
        IConsumer<RebuildLeaderboardsCommand>
{
    private const int PlayersReadTogether = 50;
    private const MixEnum Pad = MixEnum.Phoenix2;

    private static readonly TimeSpan QuietTime = TimeSpan.FromSeconds(30);

    private static readonly MixEnum[] Mixes = Enum.GetValues<MixEnum>().Where(m => m.HasPumbility()).ToArray();

    public sealed record CountOnceQuietCommand(Guid UserId, MixEnum Mix);

    public Task Consume(ConsumeContext<StoredScoresChangedEvent> context)
    {
        return WaitForQuiet(context.Message.UserId, context.Message.Mix, context.CancellationToken);
    }

    public Task Consume(ConsumeContext<ChallengeEntriesChangedEvent> context)
    {
        return WaitForQuiet(context.Message.UserId, context.Message.Mix, context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<CountOnceQuietCommand> context)
    {
        var (userId, mix) = context.Message;
        if (!busyPlayers.TryStopWaiting((userId, mix), dateTime.Now, out var quietAt))
        {
            await CountAt(quietAt, userId, mix, context.CancellationToken);
            return;
        }

        var boards = await EntriesOf(mix, new[] { userId }, context.CancellationToken);
        await Count(await FactsOf(mix, context.CancellationToken), userId, boards[userId], context.CancellationToken);
        await CountForEveryone(mix, context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<RebuildLeaderboardsCommand> context)
    {
        var cancellationToken = context.CancellationToken;
        foreach (var mix in Mixes)
        {
            var facts = await FactsOf(mix, cancellationToken);
            var players = (await storedScores.GetPlayers(mix, cancellationToken))
                .Union(await entries.GetPlayers(mix, cancellationToken))
                .Union(await numbers.GetPlayers(mix, cancellationToken))
                .ToArray();
            var counted = 0;
            foreach (var together in players.Chunk(PlayersReadTogether))
                counted += await CountEach(facts, together, cancellationToken);

            logger.LogInformation("Worked out the numbers of {Counted} of {Total} players on {Mix}", counted,
                players.Length, mix);

            try
            {
                await CountForEveryone(mix, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Counting who is first on each chart of {Mix} failed", mix);
            }

            try
            {
                await mondays.Keep(mix, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Keeping what the boards of {Mix} say on Monday failed", mix);
            }
        }
    }

    private async Task WaitForQuiet(Guid userId, MixEnum mix, CancellationToken cancellationToken)
    {
        if (!Mixes.Contains(mix)) return;

        var quietAt = dateTime.Now + QuietTime;
        if (busyPlayers.StartWaiting((userId, mix), quietAt)) await CountAt(quietAt, userId, mix, cancellationToken);
    }

    private Task CountAt(DateTimeOffset quietAt, Guid userId, MixEnum mix, CancellationToken cancellationToken)
    {
        return scheduler.SchedulePublish(quietAt.UtcDateTime, new CountOnceQuietCommand(userId, mix),
            cancellationToken);
    }

    private async Task<int> CountEach(MixFacts facts, IReadOnlyCollection<Guid> players,
        CancellationToken cancellationToken)
    {
        var counted = 0;
        try
        {
            var boards = await EntriesOf(facts.Mix, players, cancellationToken);
            foreach (var userId in players)
                try
                {
                    await Count(facts, userId, boards[userId], cancellationToken);
                    counted++;
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "Working out the numbers of {UserId} on {Mix} failed", userId, facts.Mix);
                }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Reading the weekly and daily entries of {Players} players on {Mix} failed",
                players.Count, facts.Mix);
        }

        return counted;
    }

    private async Task Count(MixFacts facts, Guid userId, ChallengeEntries boards,
        CancellationToken cancellationToken)
    {
        var stored = await storedScores.GetStoredScores(facts.Mix, userId, cancellationToken);
        var onPad = PlayerNumberKind.PadAndKeyboard.IsOn(facts.Mix)
            ? (await scores.GetBestScores(Pad, userId, cancellationToken)).ToArray()
            : Array.Empty<RecordedPhoenixScore>();
        await numbers.Save(facts.Mix, userId, PlayerNumbers.WorkOut(stored, boards, onPad, facts), cancellationToken);
    }

    private async Task<IReadOnlyDictionary<Guid, ChallengeEntries>> EntriesOf(MixEnum mix,
        IReadOnlyCollection<Guid> players, CancellationToken cancellationToken)
    {
        var weekly = (await entries.GetWeeklyEntries(mix, players, cancellationToken)).ToLookup(e => e.UserId);
        var daily = (await entries.GetDailyEntries(mix, players, cancellationToken)).ToLookup(e => e.UserId);
        return players.ToDictionary(id => id, id => new ChallengeEntries(weekly[id].ToArray(), daily[id].ToArray()));
    }

    private async Task CountForEveryone(MixEnum mix, CancellationToken cancellationToken)
    {
        if (!PlayerNumberKind.ChartFirsts.IsOn(mix)) return;

        var firsts = await storedScores.GetChartFirsts(mix, cancellationToken);
        var bestPlacements = PlayerNumberKind.BestChartPlacement.IsOn(mix)
            ? await storedScores.GetBestPlacements(mix, cancellationToken)
            : Array.Empty<ChartPlacement>();
        await numbers.SaveForEveryone(mix, PlayerNumbers.OfEveryone(firsts, bestPlacements), cancellationToken);
    }

    private async Task<MixFacts> FactsOf(MixEnum mix, CancellationToken cancellationToken)
    {
        return new MixFacts(mix, await charts.GetCharts(mix, cancellationToken: cancellationToken),
            (await mediator.Send(new GetHoldTickProfileQuery(mix), cancellationToken)).Charts,
            await dailySteps.GetLimboDays(mix, cancellationToken),
            PlayerNumberKind.RarestPass.IsOn(mix) ? await storedScores.GetPublicPasses(mix, cancellationToken) : null);
    }
}
