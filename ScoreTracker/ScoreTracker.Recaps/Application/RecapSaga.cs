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
        var crowd = new Crowd(everybody);
        var badges = BadgesOf(everybody, crowd);
        var achievements = AchievementsOf(everybody, badges, new Others(everybody, crowd, badges, readAt));
        var saved = 0;
        foreach (var together in everybody.Players.Where(player => achievements.ContainsKey(player.Id))
                     .Chunk(RecapsSavedTogether))
            saved += await Save(edition, readAt, together.Select(player => Try(player, edition,
                () => RecapWriter.Write(player, everybody, badges[player.Id], achievements[player.Id])))
                .OfType<Recap>().ToArray(), cancellationToken);

        await recaps.DeleteAllBut(edition.Key, readAt, everybody.Players.Select(p => p.Id).ToHashSet(),
            cancellationToken);
        await recaps.SaveShared(edition.Key, readAt, new RecapShared(everybody.Players.Count(p => !p.IsSecondAccount))
        {
            BadgeHolders = Badges.HoldersAmong(OfEverybodyCounted(everybody, badges)),
            AchievementHolders = Achievements.HoldersAmong(OfEverybodyCounted(everybody, achievements))
        }, cancellationToken);
        logger.LogInformation("Worked out the {Edition} recaps of {Saved} of {Total} players", edition.Key, saved,
            everybody.Players.Count);
    }

    private IReadOnlyDictionary<Guid, IReadOnlyDictionary<Badge2026, MeasuredBadge>> BadgesOf(Everybody everybody,
        Crowd crowd)
    {
        return everybody.Players
            .Select(player => (player.Id, Badges: Try(player, everybody.Edition, () => Badges.Of(player, crowd))))
            .Where(player => player.Badges != null)
            .ToDictionary(player => player.Id, player => player.Badges!);
    }

    private IReadOnlyDictionary<Guid, IReadOnlyDictionary<Achievement2026, Deed>> AchievementsOf(Everybody everybody,
        IReadOnlyDictionary<Guid, IReadOnlyDictionary<Badge2026, MeasuredBadge>> badges, Others others)
    {
        return everybody.Players.Where(player => badges.ContainsKey(player.Id))
            .Select(player => (player.Id, Achievements: Try(player, everybody.Edition,
                () => Achievements.Of(player, badges[player.Id], others))))
            .Where(player => player.Achievements != null)
            .ToDictionary(player => player.Id, player => player.Achievements!);
    }

    private static T[] OfEverybodyCounted<T>(Everybody everybody, IReadOnlyDictionary<Guid, T> workedOut)
    {
        return everybody.Players.Where(player => !player.IsSecondAccount && workedOut.ContainsKey(player.Id))
            .Select(player => workedOut[player.Id]).ToArray();
    }

    private T? Try<T>(RecapPlayer player, RecapEdition edition, Func<T> workOut) where T : class
    {
        try
        {
            return workOut();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Working out the {Edition} recap of {UserId} failed", edition.Key, player.Id);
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
