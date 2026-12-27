using MediatR;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;

namespace ScoreTracker.Communities.Application;

internal sealed class GetMyCommunityHighlightsHandler
    : IRequestHandler<GetMyCommunityHighlightsQuery, IEnumerable<PlayerHighlightRecord>>
{
    private readonly ICurrentUserAccessor _currentUser;
    private readonly CommunityFinder _finder;
    private readonly ICommunityHighlightRepository _index;
    private readonly IMediator _mediator;

    public GetMyCommunityHighlightsHandler(ICommunityHighlightRepository index,
        ICurrentUserAccessor currentUser, IMediator mediator, CommunityFinder finder)
    {
        _finder = finder;
        _index = index;
        _currentUser = currentUser;
        _mediator = mediator;
    }

    public async Task<IEnumerable<PlayerHighlightRecord>> Handle(GetMyCommunityHighlightsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsLoggedIn || request.Communities.Count == 0)
            return Array.Empty<PlayerHighlightRecord>();

        var userId = _currentUser.User.Id;
        var eventIds = await _index.GetVisibleEventIds(userId, request.Communities, _finder.ShowsPlaces,
            request.Mix, request.Take, cancellationToken);
        if (eventIds.Count == 0) return Array.Empty<PlayerHighlightRecord>();

        var records = (await _mediator.Send(new GetPlayerHighlightsForEventsQuery(eventIds), cancellationToken))
            .ToDictionary(r => r.EventId);

        return eventIds
            .Where(records.ContainsKey)
            .Select(id => records[id])
            .Where(r => request.IncludeOwnWins || r.UserId != userId)
            .ToArray();
    }
}
