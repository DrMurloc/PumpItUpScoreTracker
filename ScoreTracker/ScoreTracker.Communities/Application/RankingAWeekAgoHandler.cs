using MediatR;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Communities.Application;

internal sealed class RankingAWeekAgoHandler(
    ActivityPictures pictures,
    ICurrentUserAccessor currentUser,
    IUserReader users,
    IPlayerStatsReader playerStats,
    IMediator mediator)
    : IRequestHandler<GetRankingAWeekAgoQuery, IReadOnlyDictionary<PumbilityPool, IReadOnlyList<RankedAWeekAgoRecord>>>
{
    public async Task<IReadOnlyDictionary<PumbilityPool, IReadOnlyList<RankedAWeekAgoRecord>>> Handle(
        GetRankingAWeekAgoQuery request, CancellationToken cancellationToken)
    {
        var community = await mediator.Send(new GetCommunityQuery(request.CommunityName), cancellationToken);
        var boards = CommunityBoard.WithAWeekAgo(request.Mix);
        if (boards.Count == 0) return new Dictionary<PumbilityPool, IReadOnlyList<RankedAWeekAgoRecord>>();

        var reader = currentUser.IsLoggedIn ? currentUser.User.Id : (Guid?)null;
        var people = CommunityPeople.Of(community, await users.GetUsers(community.MemberIds, cancellationToken));
        var stats = (await playerStats.GetStats(request.Mix, people.Members
                .Where(member => people.IsSeenBy(reader, member) && (request.WithGuests || people.IsAtHome(member)))
                .Select(member => member.UserId).ToArray(), cancellationToken))
            .ToArray();
        var picture = await pictures.Get(request.Mix, cancellationToken);
        return boards.ToDictionary(board => board, board => CommunityBoard.Rank(board, stats, picture.RiseInAWeek));
    }
}
