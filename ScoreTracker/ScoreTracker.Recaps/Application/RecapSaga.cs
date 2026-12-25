using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Messages;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;

namespace ScoreTracker.Recaps.Application;

internal sealed class RecapSaga(
        EverybodyReader reader,
        RecapMaker maker,
        IRecapRepository recaps,
        RecapGate gate,
        RecapRuns runs,
        KeptMornings mornings,
        BusyPlayers busyPlayers,
        PurgedAccounts purged,
        IMessageScheduler scheduler,
        IDateTimeOffsetAccessor dateTime,
        ILogger<RecapSaga> logger)
    : IConsumer<RebuildRecapsCommand>,
        IConsumer<RecapSaga.WorkOutOnceQuietCommand>,
        IConsumer<PlayerScoreDataDeletedEvent>
{
    private const int RecapsSavedTogether = 100;

    public sealed record WorkOutOnceQuietCommand(Guid UserId);

    public async Task Consume(ConsumeContext<RebuildRecapsCommand> context)
    {
        foreach (var edition in RecapEditions.All)
            if (edition.IsFinalAt(dateTime.Now)) await mornings.Forget(edition, context.CancellationToken);
            else await WorkEverybodyOut(edition, context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<WorkOutOnceQuietCommand> context)
    {
        var userId = context.Message.UserId;
        using var turn = await gate.Enter(context.CancellationToken);
        if (!busyPlayers.TryStopWaiting(userId, dateTime.Now, out var quietAt))
        {
            await scheduler.SchedulePublish(quietAt.UtcDateTime, context.Message, context.CancellationToken);
            return;
        }

        runs.HadATurn(userId);
        foreach (var edition in RecapEditions.All.Where(e => !e.IsFinalAt(dateTime.Now)))
            if (await mornings.Of(edition, context.CancellationToken) is { } morning)
                await WorkOut(userId, morning, context.CancellationToken);
            else if (runs.MayStartForAnImport()) await context.Publish(new RebuildRecapsCommand(), context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<PlayerScoreDataDeletedEvent> context)
    {
        var deleted = context.Message;
        if (!deleted.BestScores && !deleted.PlayHistory) return;

        using var turn = await gate.Enter(context.CancellationToken);
        runs.HadATurn(deleted.UserId);
        foreach (var edition in RecapEditions.All.Where(e => e.IsFinalAt(dateTime.Now)
                                                             && (deleted.Mix is not { } mix || e.Mixes.Contains(mix))))
            await recaps.Delete(edition.Key, deleted.UserId, context.CancellationToken);
    }

    private async Task WorkEverybodyOut(RecapEdition edition, CancellationToken cancellationToken)
    {
        using var run = await runs.Start(cancellationToken);
        var readAt = dateTime.Now;
        var everybody = await reader.Read(edition, cancellationToken);
        var morning = await WorkOutAndSave(everybody, readAt, cancellationToken);
        await recaps.SaveMorning(morning, cancellationToken);
    }

    private async Task<Morning> WorkOutAndSave(Everybody everybody, DateTimeOffset readAt, CancellationToken cancellationToken)
    {
        using var turn = await gate.Enter(cancellationToken);
        var edition = everybody.Edition;
        everybody = everybody with { Players = everybody.Players.Where(player => !purged.Contains(player.Id)).ToArray() };
        var players = everybody.Players.Select(player => player.Id).ToHashSet();
        var meanwhile = runs.WhoHadATurnMeanwhile();
        var before = await recaps.GetSummaries(edition.Key, null, cancellationToken);
        var (morning, workedOut) = maker.Make(everybody, before, readAt);
        mornings.Keep(morning);
        var saved = 0;
        foreach (var together in workedOut.Where(recap => !meanwhile.Contains(recap.UserId)).Chunk(RecapsSavedTogether))
            saved += await Save(edition, readAt, together, cancellationToken);

        await recaps.DeleteAllBut(edition.Key, readAt, players, cancellationToken);
        await recaps.SaveShared(edition.Key, readAt, morning.InEveryDeck(), cancellationToken);
        logger.LogInformation("Worked out the {Edition} recaps of {Saved} of {Total} players", edition.Key, saved,
            players.Count);
        if (!edition.IsFinalAt(dateTime.Now))
            foreach (var userId in meanwhile) await WorkOut(userId, morning, cancellationToken);

        return morning;
    }

    private async Task WorkOut(Guid userId, Morning morning, CancellationToken cancellationToken)
    {
        var (edition, readAt) = (morning.Edition.Key, dateTime.Now);
        try
        {
            if (await reader.ReadOne(userId, morning, cancellationToken) is not { } player)
            {
                await recaps.Delete(edition, userId, cancellationToken);
                return;
            }

            if (player.FirstSeen == null) return;

            var before = await recaps.GetSummaries(edition, new[] { userId }, cancellationToken);
            if (maker.MakeOne(player, before.GetValueOrDefault(userId), morning) is not { } recap) return;

            await recaps.Save(edition, readAt, new[] { recap }, cancellationToken);
            logger.LogInformation("Worked out the {Edition} recap of {UserId} in {Elapsed}", edition, userId, dateTime.Now - readAt);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Working out the {Edition} recap of {UserId} alone failed", edition, userId);
        }
    }

    private async Task<int> Save(RecapEdition edition, DateTimeOffset readAt, IReadOnlyCollection<Recap> workedOut,
        CancellationToken cancellationToken)
    {
        try
        {
            await recaps.Save(edition.Key, readAt, workedOut, cancellationToken);
            return workedOut.Count;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Saving {Recaps} recaps of {Edition} failed", workedOut.Count, edition.Key);
            return 0;
        }
    }
}
