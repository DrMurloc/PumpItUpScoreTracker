using MediatR;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.Rivals.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Rivals.Application;

internal sealed class RivalAdder
{
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IMediator _mediator;
    private readonly IRivalRepository _rivals;
    private readonly IUserReader _users;
    private readonly IPlayerVisibilityReader _visibility;

    public RivalAdder(IRivalRepository rivals, IUserReader users, IMediator mediator,
        IPlayerVisibilityReader visibility, IDateTimeOffsetAccessor dateTime)
    {
        _rivals = rivals;
        _users = users;
        _mediator = mediator;
        _visibility = visibility;
        _dateTime = dateTime;
    }

    public async Task<Guid> Add(Guid ownerUserId, Guid? targetUserId, string? targetTag, bool viaInviteCode,
        CancellationToken cancellationToken)
    {
        if (targetUserId == null && string.IsNullOrWhiteSpace(targetTag))
            throw new RivalNotAvailableException();

        var (resolvedUserId, resolvedTag) =
            await ResolveTarget(targetUserId, targetTag, cancellationToken);

        var candidate = await BuildCandidate(ownerUserId, resolvedUserId, viaInviteCode, cancellationToken);
        var verdict = RivalVisibilityPolicy.CanAdd(candidate);
        if (!verdict.Allowed) throw new RivalNotAvailableException();

        var existing = (await _rivals.GetRivalsOwnedBy(ownerUserId, cancellationToken))
            .FirstOrDefault(e => resolvedUserId != null
                ? e.TargetUserId == resolvedUserId
                : string.Equals(e.TargetTag, resolvedTag, StringComparison.OrdinalIgnoreCase));
        if (existing != null) return existing.Id;

        var edge = new RivalEdge(Guid.NewGuid(), ownerUserId, resolvedUserId, resolvedTag, _dateTime.Now);
        await _rivals.Add(edge, cancellationToken);
        return edge.Id;
    }

    private async Task<(Guid? UserId, string? Tag)> ResolveTarget(Guid? targetUserId, string? targetTag,
        CancellationToken cancellationToken)
    {
        if (targetUserId != null) return (targetUserId, null);

        var resolved = await _mediator.Send(new ResolveOfficialPlayerQuery(MixEnum.Phoenix, targetTag!),
                           cancellationToken)
                       ?? await _mediator.Send(new ResolveOfficialPlayerQuery(MixEnum.Phoenix2, targetTag!),
                           cancellationToken);
        if (resolved == null) throw new RivalNotAvailableException();

        return resolved.LinkedUserId != null ? (resolved.LinkedUserId, null) : (null, resolved.Tag);
    }

    private async Task<RivalAddCandidate> BuildCandidate(Guid ownerUserId, Guid? resolvedUserId,
        bool viaInviteCode, CancellationToken cancellationToken)
    {
        if (resolvedUserId == null)
            return new RivalAddCandidate(null, false, false, viaInviteCode, false, false);

        var targetUserId = resolvedUserId.Value;
        if (targetUserId == ownerUserId)
            return new RivalAddCandidate(targetUserId, false, false, false, false, true);

        var blocked = await _rivals.IsBlockedEitherWay(ownerUserId, targetUserId, cancellationToken);
        var target = await _users.GetUser(targetUserId, cancellationToken);
        var sharesCommunity = target is { IsPublic: false } && !viaInviteCode
                              && (await _visibility.GetAudience(ownerUserId, cancellationToken))
                              .SharedCommunitiesByMember.ContainsKey(targetUserId);

        return new RivalAddCandidate(targetUserId, target?.IsPublic ?? false, sharesCommunity, viaInviteCode,
            blocked, false);
    }
}
