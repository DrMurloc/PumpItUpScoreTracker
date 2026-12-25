using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Messages;
using ScoreTracker.Recaps.Domain;

namespace ScoreTracker.Recaps.Application;

internal sealed class RecapSaga(
        EverybodyReader reader,
        RecapMaker maker,
        IRecapRepository recaps,
        RecapGate gate,
        IDateTimeOffsetAccessor dateTime,
        ILogger<RecapSaga> logger)
    : IConsumer<RebuildRecapsCommand>,
        IConsumer<PlayerScoreDataDeletedEvent>
{
    private const int RecapsSavedTogether = 25;

    public async Task Consume(ConsumeContext<RebuildRecapsCommand> context)
    {
        using var turn = await gate.Enter(context.CancellationToken);
        foreach (var edition in RecapEditions.All.Where(e => !e.IsFinalAt(dateTime.Now)))
            try
            {
                await WorkEverybodyOut(edition, context.CancellationToken);
            }
            catch (Exception ex) when (!context.CancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Working out the {Edition} recaps failed", edition.Key);
            }
    }

    public async Task Consume(ConsumeContext<PlayerScoreDataDeletedEvent> context)
    {
        var deleted = context.Message;
        if (!deleted.BestScores && !deleted.PlayHistory) return;

        using var turn = await gate.Enter(context.CancellationToken);
        foreach (var edition in RecapEditions.All.Where(e => e.IsFinalAt(dateTime.Now)
                                                             && (deleted.Mix is not { } mix || e.Mixes.Contains(mix))))
            await recaps.Delete(edition.Key, deleted.UserId, context.CancellationToken);
    }

    private async Task WorkEverybodyOut(RecapEdition edition, CancellationToken cancellationToken)
    {
        var readAt = dateTime.Now;
        logger.LogInformation("Working out the {Edition} recaps started", edition.Key);
        var everybody = await reader.Read(edition, cancellationToken);
        var players = everybody.Players.Select(player => player.Id).ToHashSet();
        var before = await recaps.GetSummaries(edition.Key, null, cancellationToken);
        var (shared, workedOut) = maker.Make(everybody, before, readAt);
        var saved = 0;
        foreach (var together in workedOut.Chunk(RecapsSavedTogether))
            saved += await Save(edition, readAt, together, cancellationToken);

        await recaps.DeleteAllBut(edition.Key, readAt, players, cancellationToken);
        await recaps.SaveShared(edition.Key, readAt, shared, cancellationToken);
        logger.LogInformation("Worked out the {Edition} recaps of {Saved} of {Total} players in {Elapsed}", edition.Key,
            saved, players.Count, dateTime.Now - readAt);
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
