using MediatR;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Identity.Domain;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Identity.Application;

internal sealed class AccountDeletionHandlers(
        IAccountDeletionRepository deletions,
        IUserRepository users,
        ICommunityReader communities,
        IDateTimeOffsetAccessor dateTime)
    : IRequestHandler<RequestAccountDeletionCommand, AccountDeletionResult>,
        IRequestHandler<CancelAccountDeletionCommand>,
        IRequestHandler<GetPendingAccountDeletionQuery, PendingAccountDeletion?>,
        IRequestHandler<GetAccountDeletionBlockersQuery, IReadOnlyList<OwnedCommunityRecord>>
{
    private static readonly TimeSpan GracePeriod = TimeSpan.FromDays(7);

    public async Task<AccountDeletionResult> Handle(RequestAccountDeletionCommand request,
        CancellationToken cancellationToken)
    {
        var requester = await users.GetUser(request.UserId, cancellationToken);
        if (requester?.IsAdmin == true) return new AccountDeletionResult(AccountDeletionOutcome.NotPermitted);

        var existing = await deletions.GetPending(request.UserId, cancellationToken);
        if (existing != null)
            return new AccountDeletionResult(AccountDeletionOutcome.AlreadyScheduled, existing.PurgeAfter);

        var owned = (await communities.GetOwnedCommunities(request.UserId, cancellationToken)).ToArray();
        if (owned.Length > 0)
            return new AccountDeletionResult(AccountDeletionOutcome.BlockedByOwnedCommunities,
                OwnedCommunities: owned);

        if (requester == null) return new AccountDeletionResult(AccountDeletionOutcome.Scheduled);

        var now = dateTime.Now;
        await deletions.Save(new AccountDeletionRequest(Guid.NewGuid(), request.UserId, now,
            now + GracePeriod, null, null, requester.IsPublic, requester.GameTag?.ToString()),
            cancellationToken);

        await users.SaveUser(requester with { IsPublic = false, GameTag = null, ClaimsInvalidatedAt = now },
            cancellationToken);

        return new AccountDeletionResult(AccountDeletionOutcome.Scheduled, now + GracePeriod);
    }

    public async Task Handle(CancelAccountDeletionCommand request, CancellationToken cancellationToken)
    {
        var pending = await deletions.GetPending(request.UserId, cancellationToken);
        if (pending == null) return;

        await deletions.Save(pending with { CancelledAt = dateTime.Now }, cancellationToken);

        var user = await users.GetUser(request.UserId, cancellationToken);
        if (user == null) return;

        await users.SaveUser(user with
        {
            IsPublic = pending.WasPublic,
            GameTag = pending.GameTag == null ? (Name?)null : Name.From(pending.GameTag)
        }, cancellationToken);
    }

    public async Task<IReadOnlyList<OwnedCommunityRecord>> Handle(GetAccountDeletionBlockersQuery request,
        CancellationToken cancellationToken)
    {
        return (await communities.GetOwnedCommunities(request.UserId, cancellationToken)).ToArray();
    }

    public async Task<PendingAccountDeletion?> Handle(GetPendingAccountDeletionQuery request,
        CancellationToken cancellationToken)
    {
        var pending = await deletions.GetPending(request.UserId, cancellationToken);
        return pending == null ? null : new PendingAccountDeletion(pending.RequestedAt, pending.PurgeAfter);
    }
}
