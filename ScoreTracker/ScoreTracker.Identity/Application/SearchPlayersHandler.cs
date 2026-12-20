using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Queries;

namespace ScoreTracker.Identity.Application;

internal sealed class SearchPlayersHandler : IRequestHandler<SearchPlayersQuery, IReadOnlyList<PlayerSearchHit>>
{
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IUserRepository _users;
    private readonly IPlayerVisibilityReader _visibility;

    public SearchPlayersHandler(IUserRepository users, IPlayerVisibilityReader visibility,
        ICurrentUserAccessor currentUser)
    {
        _users = users;
        _visibility = visibility;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<PlayerSearchHit>> Handle(SearchPlayersQuery request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Term) || request.Take <= 0) return Array.Empty<PlayerSearchHit>();

        var viewer = _currentUser.IsLoggedIn ? _currentUser.User.Id : (Guid?)null;
        var audience = await _visibility.GetAudience(viewer, cancellationToken);
        var users = await _users.SearchVisibleUsers(request.Term.Trim(), request.Take, audience.VisibleUserIds,
            cancellationToken);

        return users
            .Select(u => new PlayerSearchHit(u.Id, u.Name, u.GameTag, u.ProfileImage, u.Country,
                audience.Describe(u.Id, u.IsPublic)))
            .ToArray();
    }
}
