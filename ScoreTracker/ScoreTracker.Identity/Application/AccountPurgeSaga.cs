using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Messages;
using ScoreTracker.Identity.Domain;

namespace ScoreTracker.Identity.Application;

internal sealed class AccountPurgeSaga : IConsumer<ProcessAccountPurgesCommand>
{
    private static readonly TimeSpan RefireWindow = TimeSpan.FromDays(7);

    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly ILogger<AccountPurgeSaga> _logger;
    private readonly IMergeRequestRepository _merges;
    private readonly IAccountDeletionRepository _deletions;
    private readonly IAccountPurgeRepository _purge;
    private readonly IScoreLeftoverReader _scores;

    public AccountPurgeSaga(IMergeRequestRepository merges, IAccountDeletionRepository deletions,
        IAccountPurgeRepository purge, IScoreLeftoverReader scores, IDateTimeOffsetAccessor dateTime,
        ILogger<AccountPurgeSaga> logger)
    {
        _merges = merges;
        _deletions = deletions;
        _purge = purge;
        _scores = scores;
        _dateTime = dateTime;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ProcessAccountPurgesCommand> context)
    {
        var now = _dateTime.Now;
        await PurgeMerges(context, now);
        await PurgeSelfServeDeletions(context, now);
    }

    private async Task PurgeSelfServeDeletions(ConsumeContext<ProcessAccountPurgesCommand> context,
        DateTimeOffset now)
    {
        foreach (var deletion in await _deletions.GetPurgeable(now, context.CancellationToken))
            await OnItsOwn(deletion.UserId, () => PurgeSelfServeDeletion(context, deletion, now),
                context.CancellationToken);
    }

    private async Task PurgeSelfServeDeletion(ConsumeContext<ProcessAccountPurgesCommand> context,
        AccountDeletionRequest deletion, DateTimeOffset now)
    {
        _logger.LogInformation("Purging deleted account {UserId} (request {RequestId})",
            deletion.UserId, deletion.Id);
        await context.Publish(new AccountPurgeStartedEvent(deletion.UserId), context.CancellationToken);
        await _purge.DeleteIdentityData(deletion.UserId, context.CancellationToken);

        if (now < deletion.PurgeAfter + RefireWindow) return;
        if (!await TryRemove(deletion.UserId, context.CancellationToken)) return;

        await _deletions.Save(deletion with { PurgedAt = now, GameTag = null }, context.CancellationToken);
    }

    private async Task PurgeMerges(ConsumeContext<ProcessAccountPurgesCommand> context, DateTimeOffset now)
    {
        foreach (var merge in await _merges.GetPurgeable(now, context.CancellationToken))
            await OnItsOwn(merge.RetiredUserId, () => PurgeMerge(context, merge, now), context.CancellationToken);
    }

    private async Task PurgeMerge(ConsumeContext<ProcessAccountPurgesCommand> context, MergeRequest merge,
        DateTimeOffset now)
    {
        _logger.LogInformation("Purging retired account {RetiredUserId} (merge {MergeId})",
            merge.RetiredUserId, merge.Id);
        await context.Publish(new AccountPurgeStartedEvent(merge.RetiredUserId), context.CancellationToken);
        await _purge.DeleteIdentityData(merge.RetiredUserId, context.CancellationToken);

        if (now >= merge.PurgeAfter + RefireWindow && await TryRemove(merge.RetiredUserId, context.CancellationToken))
        {
            await _merges.Save(merge with { State = MergeState.Purged, PurgedAt = now }, context.CancellationToken);
        }
        else if (merge.State == MergeState.Active)
        {
            await _merges.Save(merge with { State = MergeState.Purging, PurgedAt = merge.PurgedAt ?? now },
                context.CancellationToken);
        }
    }

    private async Task<bool> TryRemove(Guid userId, CancellationToken cancellationToken)
    {
        if (await _scores.HasScores(userId, cancellationToken))
        {
            _logger.LogInformation("Account {UserId} stays for another pass: it still has scores", userId);
            return false;
        }

        await _purge.DeleteUser(userId, cancellationToken);
        return true;
    }

    private async Task OnItsOwn(Guid userId, Func<Task> purge, CancellationToken cancellationToken)
    {
        try
        {
            await purge();
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(e, "Purging account {UserId} failed; the next run tries again", userId);
        }
    }
}
