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
        IRecapRepository recaps,
        RecapGate gate,
        IDateTimeOffsetAccessor dateTime,
        ILogger<RecapSaga> logger)
    : IConsumer<RebuildRecapsCommand>,
        IConsumer<PlayerScoreDataDeletedEvent>
{
    private const int RecapsSavedTogether = 100;

    public async Task Consume(ConsumeContext<RebuildRecapsCommand> context)
    {
        using var turn = await gate.Enter(context.CancellationToken);
        foreach (var edition in RecapEditions.All.Where(e => !e.IsFinalAt(dateTime.Now)))
            await WorkEverybodyOut(edition, context.CancellationToken);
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
        var everybody = await reader.Read(edition, cancellationToken);
        var saved = 0;
        foreach (var together in everybody.Players.Chunk(RecapsSavedTogether))
            saved += await Save(edition, readAt, together.Select(player => WorkOut(player, everybody)).OfType<Recap>()
                .ToArray(), cancellationToken);

        await recaps.DeleteAllBut(edition.Key, readAt, everybody.Players.Select(p => p.Id).ToHashSet(),
            cancellationToken);
        await recaps.SaveShared(edition.Key, readAt,
            new RecapShared(everybody.Players.Count(p => !p.IsSecondAccount)), cancellationToken);
        logger.LogInformation("Worked out the {Edition} recaps of {Saved} of {Total} players", edition.Key, saved,
            everybody.Players.Count);
    }

    private Recap? WorkOut(RecapPlayer player, Everybody everybody)
    {
        try
        {
            return RecapWriter.Write(player, everybody);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Working out the {Edition} recap of {UserId} failed", everybody.Edition.Key, player.Id);
            return null;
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
