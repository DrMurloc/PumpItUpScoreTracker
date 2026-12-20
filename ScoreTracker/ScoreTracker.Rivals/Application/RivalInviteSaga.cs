using MediatR;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Commands;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.Rivals.Domain;

namespace ScoreTracker.Rivals.Application;

internal sealed class RivalInviteSaga :
    IRequestHandler<GetMyRivalInviteCodeQuery, string?>,
    IRequestHandler<RecycleRivalInviteCodeCommand, string>,
    IRequestHandler<GetRivalInvitePreviewQuery, RivalInvitePreviewRecord?>,
    IRequestHandler<RedeemRivalInviteCodeCommand, Guid>
{
    private const int GenerationAttempts = 5;

    private readonly RivalAdder _adder;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IRivalInviteCodeRepository _invites;
    private readonly IRandomNumberGenerator _random;
    private readonly IRivalRepository _rivals;
    private readonly IUserReader _users;

    public RivalInviteSaga(IRivalInviteCodeRepository invites, IRivalRepository rivals, IUserReader users,
        ICurrentUserAccessor currentUser, IRandomNumberGenerator random, IDateTimeOffsetAccessor dateTime,
        RivalAdder adder)
    {
        _invites = invites;
        _rivals = rivals;
        _users = users;
        _currentUser = currentUser;
        _random = random;
        _dateTime = dateTime;
        _adder = adder;
    }

    public async Task<string?> Handle(GetMyRivalInviteCodeQuery request, CancellationToken cancellationToken)
    {
        var me = _currentUser.User;
        if (me.IsPublic) return null;

        var existing = await _invites.GetCodeFor(me.Id, cancellationToken);
        return existing ?? await Mint(me.Id, cancellationToken);
    }

    public async Task<string> Handle(RecycleRivalInviteCodeCommand request, CancellationToken cancellationToken)
    {
        return await Mint(_currentUser.User.Id, cancellationToken);
    }

    public async Task<RivalInvitePreviewRecord?> Handle(GetRivalInvitePreviewQuery request,
        CancellationToken cancellationToken)
    {
        if (!RivalInviteCode.TryParse(request.Code, out var code)) return null;

        var ownerId = await _invites.GetUserForCode(code, cancellationToken);
        if (ownerId == null) return null;

        var owner = await _users.GetUser(ownerId.Value, cancellationToken);
        if (owner == null) return null;

        var already = _currentUser.IsLoggedIn &&
                      await _rivals.EdgeExists(_currentUser.User.Id, ownerId.Value, null, cancellationToken);

        return new RivalInvitePreviewRecord(owner.Id, owner.Name.ToString(), owner.ProfileImage, already);
    }

    public async Task<Guid> Handle(RedeemRivalInviteCodeCommand request, CancellationToken cancellationToken)
    {
        if (!RivalInviteCode.TryParse(request.Code, out var code))
            throw new InvalidRivalInviteCodeException("It doesn't look like a code.");

        var ownerId = await _invites.GetUserForCode(code, cancellationToken);
        if (ownerId == null) throw new InvalidRivalInviteCodeException("It has expired or been replaced.");

        return await _adder.Add(_currentUser.User.Id, ownerId.Value, null, viaInviteCode: true,
            cancellationToken);
    }

    private async Task<string> Mint(Guid userId, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < GenerationAttempts; attempt++)
        {
            var candidate = RivalInviteCode.Generate(_random);
            if (await _invites.TrySetCode(userId, candidate, _dateTime.Now, cancellationToken))
                return candidate;
        }

        throw new InvalidOperationException("Could not mint an unused rival invite code.");
    }
}
