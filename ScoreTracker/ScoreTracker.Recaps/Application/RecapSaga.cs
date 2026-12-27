using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Messages;
using ScoreTracker.Recaps.Domain;

namespace ScoreTracker.Recaps.Application;

internal sealed class RecapSaga(
        RecapReader reader,
        RecapMaker maker,
        KeptPlayers kept,
        IRecapRepository recaps,
        IStoredScoreReader scores,
        RecapGate gate,
        BusyPlayers busyPlayers,
        IMessageScheduler scheduler,
        IDateTimeOffsetAccessor dateTime,
        ILogger<RecapSaga> logger)
    : IConsumer<BringRecapsUpToDateCommand>,
        IConsumer<RecapSaga.WorkOutOnceQuietCommand>,
        IConsumer<RecapSaga.WorkOutWhoWasOpenedCommand>,
        IConsumer<PlayerScoreDataDeletedEvent>
{
    private const int PlayersAtOnce = 5;
    private const int MostPlaysWorkedOutTwiceADay = 20_000;

    private static readonly TimeSpan ADay = TimeSpan.FromDays(1);
    private static readonly TimeSpan AfterAFailure = TimeSpan.FromMinutes(5);

    public sealed record WorkOutOnceQuietCommand(Guid UserId);

    public sealed record WorkOutWhoWasOpenedCommand(Guid UserId);

    public async Task Consume(ConsumeContext<BringRecapsUpToDateCommand> context)
    {
        try
        {
            var isAnybodyLeft = false;
            foreach (var edition in RecapEditions.All) isAnybodyLeft |= await WorkOutTheNextFew(edition, context.CancellationToken);
            if (isAnybodyLeft) await context.Publish(context.Message, context.CancellationToken);
        }
        catch (Exception ex) when (!context.CancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Bringing the recaps up to date failed and goes on in {Pause}", AfterAFailure);
            await scheduler.SchedulePublish((dateTime.Now + AfterAFailure).UtcDateTime, context.Message, context.CancellationToken);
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

        foreach (var edition in RecapEditions.All.Where(e => !e.IsFinalAt(dateTime.Now)))
        {
            var known = (await kept.Of(edition, context.CancellationToken)).All.GetValueOrDefault(userId);
            if (known == null
                    ? await reader.HasBeenRated(userId, context.CancellationToken)
                    : IsOlderThanADay(known) || await scores.CountPlays(userId, context.CancellationToken) <= MostPlaysWorkedOutTwiceADay)
                await WorkOut(edition, [userId], context.CancellationToken);
        }
    }

    public async Task Consume(ConsumeContext<WorkOutWhoWasOpenedCommand> context)
    {
        var userId = context.Message.UserId;
        using var turn = await gate.Enter(context.CancellationToken);
        foreach (var edition in RecapEditions.All.Where(e => !e.IsFinalAt(dateTime.Now)))
        {
            var known = await kept.Of(edition, context.CancellationToken);
            if (known.All.GetValueOrDefault(userId) is not { } player || IsOlderThanADay(player) || known.WhoIsBehind().Contains(userId))
                await WorkOut(edition, [userId], context.CancellationToken);
        }
    }

    public async Task Consume(ConsumeContext<PlayerScoreDataDeletedEvent> context)
    {
        var deleted = context.Message;
        if (!deleted.BestScores && !deleted.PlayHistory) return;

        using var turn = await gate.Enter(context.CancellationToken);
        foreach (var edition in RecapEditions.All.Where(e => e.IsFinalAt(dateTime.Now)
                                                             && (deleted.Mix is not { } mix || e.Mixes.Contains(mix))))
            await Delete(edition, deleted.UserId, context.CancellationToken);
    }

    private async Task<bool> WorkOutTheNextFew(RecapEdition edition, CancellationToken cancellationToken)
    {
        using var turn = await gate.Enter(cancellationToken);
        var isFinal = edition.IsFinalAt(dateTime.Now);
        var known = await kept.Of(edition, cancellationToken);
        var behind = isFinal ? known.WhoIsBehindAtTheEnd(edition.FinalFrom) : known.WhoIsBehind();
        if (behind.Count > 0)
        {
            await WorkOut(edition, behind.Take(PlayersAtOnce).ToArray(), cancellationToken);
            return true;
        }

        if (isFinal)
        {
            await recaps.DeleteParts(edition.Key, cancellationToken);
            kept.Forget(edition);
        }

        return false;
    }

    private async Task WorkOut(RecapEdition edition, IReadOnlyCollection<Guid> players, CancellationToken cancellationToken)
    {
        try
        {
            await WorkOutTogether(edition, players, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            if (players.Count > 1)
            {
                foreach (var player in players) await WorkOut(edition, [player], cancellationToken);
                return;
            }

            (await kept.Of(edition, cancellationToken)).SetAside(players.Single());
            logger.LogError(ex, "Working out the {Edition} recap of {UserId} failed", edition.Key, players.Single());
        }
    }

    private async Task WorkOutTogether(RecapEdition edition, IReadOnlyCollection<Guid> players, CancellationToken cancellationToken)
    {
        var readAt = dateTime.Now;
        var read = await reader.Read(edition, players, cancellationToken);
        foreach (var player in players.Where(player => !read.Scores.ContainsKey(player)))
            await Delete(edition, player, cancellationToken);

        var known = await kept.Of(edition, cancellationToken);
        var (workedOut, shared) = maker.Make(read, known, readAt);
        await recaps.Save(edition.Key, readAt, workedOut, cancellationToken);
        foreach (var player in workedOut) known.Put(player, readAt);
        if (shared != null) await recaps.SaveShared(edition.Key, readAt, shared, cancellationToken);
        logger.LogInformation("Worked out {Recaps} recaps of {Edition} for {Players} players in {Elapsed}",
            workedOut.Count(player => player.Recap != null), edition.Key, workedOut.Count, dateTime.Now - readAt);
    }

    private async Task Delete(RecapEdition edition, Guid userId, CancellationToken cancellationToken)
    {
        await recaps.Delete(edition.Key, userId, cancellationToken);
        kept.Remove(userId);
    }

    private bool IsOlderThanADay(KnownPlayer known)
    {
        return dateTime.Now - known.WorkedOutAt > ADay;
    }
}
