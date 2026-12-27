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
    private const int RecapsSavedTogether = 25;

    public sealed record WorkOutOnceQuietCommand(Guid UserId);

    public async Task Consume(ConsumeContext<RebuildRecapsCommand> context)
    {
        foreach (var edition in RecapEditions.All)
            try
            {
                if (edition.IsFinalAt(dateTime.Now)) await mornings.Forget(edition, context.CancellationToken);
                else await WorkEverybodyOut(edition, context.CancellationToken);
            }
            catch (Exception ex) when (!context.CancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Working out the {Edition} recaps failed", edition.Key);
            }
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
        logger.LogInformation("Working out the {Edition} recaps started", edition.Key);
        var everybody = await reader.Read(edition, cancellationToken);
        everybody = everybody with { Players = everybody.Players.Where(player => !purged.Contains(player.Id)).ToArray() };
        var players = everybody.Players.Select(player => player.Id).ToHashSet();
        var before = await recaps.GetSummaries(edition.Key, null, cancellationToken);
        var (morning, workedOut) = maker.Make(everybody, before, readAt);
        mornings.Keep(morning);
        var saved = 0;
        foreach (var together in workedOut.Chunk(RecapsSavedTogether))
            saved += await SaveWhoHadNoTurnMeanwhile(edition, readAt, together, cancellationToken);

        await recaps.DeleteAllBut(edition.Key, readAt, players, cancellationToken);
        await recaps.SaveShared(edition.Key, readAt, morning.InEveryDeck(), cancellationToken);
        saved += await WorkOutWhoHadATurnMeanwhile(morning, cancellationToken);
        logger.LogInformation("Worked out the {Edition} recaps of {Saved} of {Total} players in {Elapsed}", edition.Key,
            saved, players.Count, dateTime.Now - readAt);
        await Save(morning, cancellationToken);
    }

    private async Task<int> SaveWhoHadNoTurnMeanwhile(RecapEdition edition, DateTimeOffset readAt,
        IReadOnlyCollection<Recap> workedOut, CancellationToken cancellationToken)
    {
        using var turn = await gate.Enter(cancellationToken);
        var meanwhile = runs.WhoHadATurnMeanwhile();
        var theirs = workedOut.Where(recap => !meanwhile.Contains(recap.UserId) && !purged.Contains(recap.UserId)).ToArray();
        try
        {
            await recaps.Save(edition.Key, readAt, theirs, cancellationToken);
            return theirs.Length;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Saving {Recaps} recaps of {Edition} failed", theirs.Length, edition.Key);
            return 0;
        }
    }

    private async Task<int> WorkOutWhoHadATurnMeanwhile(Morning morning, CancellationToken cancellationToken)
    {
        var saved = 0;
        foreach (var userId in runs.WhoHadATurnMeanwhile())
        {
            using var turn = await gate.Enter(cancellationToken);
            if (!morning.Edition.IsFinalAt(dateTime.Now) && await WorkOut(userId, morning, cancellationToken)) saved++;
        }

        return saved;
    }

    private async Task<bool> WorkOut(Guid userId, Morning morning, CancellationToken cancellationToken)
    {
        var (edition, readAt) = (morning.Edition.Key, dateTime.Now);
        try
        {
            if (await reader.IsLeftToTheDailyRun(userId, cancellationToken)) return false;

            if (await reader.ReadOne(userId, morning, cancellationToken) is not { } player)
            {
                await recaps.Delete(edition, userId, cancellationToken);
                return false;
            }

            var before = await recaps.GetSummaries(edition, new[] { userId }, cancellationToken);
            if (player.FirstSeen == null && before.Count == 0) return false;

            if (maker.MakeOne(player, before.GetValueOrDefault(userId), morning) is not { } recap) return false;

            await recaps.Save(edition, readAt, new[] { recap }, cancellationToken);
            logger.LogInformation("Worked out the {Edition} recap of {UserId} in {Elapsed}", edition, userId, dateTime.Now - readAt);
            return true;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Working out the {Edition} recap of {UserId} alone failed", edition, userId);
            return false;
        }
    }

    private async Task Save(Morning morning, CancellationToken cancellationToken)
    {
        try
        {
            await recaps.SaveMorning(morning, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Saving what the {Edition} recaps are compared with failed", morning.Edition.Key);
        }
    }
}
