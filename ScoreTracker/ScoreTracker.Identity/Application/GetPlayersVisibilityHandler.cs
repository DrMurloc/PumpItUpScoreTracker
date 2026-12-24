using MediatR;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;

namespace ScoreTracker.Identity.Application;

internal sealed class GetPlayersVisibilityHandler
    : IRequestHandler<GetPlayersVisibilityQuery, IReadOnlyDictionary<Guid, PlayerVisibility>>
{
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IUserRepository _users;
    private readonly IPlayerVisibilityReader _visibility;

    public GetPlayersVisibilityHandler(IUserRepository users, IPlayerVisibilityReader visibility,
        ICurrentUserAccessor currentUser)
    {
        _users = users;
        _visibility = visibility;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyDictionary<Guid, PlayerVisibility>> Handle(GetPlayersVisibilityQuery request,
        CancellationToken cancellationToken)
    {
        if (request.UserIds.Count == 0) return new Dictionary<Guid, PlayerVisibility>();

        var viewer = _currentUser.IsLoggedIn ? _currentUser.User.Id : (Guid?)null;
        var audienceRead = _visibility.GetAudience(viewer, cancellationToken);
        var usersRead = _users.GetUsers(request.UserIds.Distinct(), cancellationToken);
        await Task.WhenAll(audienceRead, usersRead);

        var audience = await audienceRead;
        return (await usersRead).ToDictionary(u => u.Id, u => audience.Describe(u.Id, u.IsPublic));
    }
}
