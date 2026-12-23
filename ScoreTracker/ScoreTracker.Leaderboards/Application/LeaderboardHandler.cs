using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Leaderboards.Application;

internal sealed class LeaderboardHandler(
        MixStandingsReader standings,
        IPlayerVisibilityReader visibility,
        ICurrentUserAccessor currentUser)
    : IRequestHandler<GetLeaderboardQuery, LeaderboardPage>
{
    public async Task<LeaderboardPage> Handle(GetLeaderboardQuery request, CancellationToken cancellationToken)
    {
        var viewer = currentUser.IsLoggedIn ? currentUser.User : null;
        var audience = await visibility.GetAudience(viewer?.Id, cancellationToken);
        var mix = await standings.Read(request.Mix, cancellationToken);
        var seen = mix.SeenBy(audience);

        var boards = LeaderboardKinds.On(request.Mix);
        var board = request.Board is { } asked && boards.Contains(asked) ? asked : boards[0];
        var filter = OfferedTo(viewer, audience, request.Filter);
        var ranked = board.Rank(seen.Where(p => Keeps(filter, viewer, p)));

        var find = request.Find?.Trim();
        var found = string.IsNullOrEmpty(find) ? ranked : ranked.Where(r => r.Player.Name.Contains(find)).ToArray();
        var pages = PageOf(Math.Max(found.Count, 1) - 1);
        var page = Math.Clamp(request.Page, 1, pages);
        return new LeaderboardPage(
            new LeaderboardsSummary(mix.ReadAt, seen.Count(p => boards.Any(b => b.FigureOf(p.Figures) > 0))),
            boards, board, filter,
            found.Skip((page - 1) * LeaderboardPage.Size).Take(LeaderboardPage.Size).ToArray(),
            ranked.Count, page, pages, StandingIn(ranked), viewer?.Country, audience.Communities);
    }

    private static LeaderboardFilter OfferedTo(User? viewer, PlayerAudience audience, LeaderboardFilter? asked)
    {
        var isOffered = asked?.Crowd switch
        {
            LeaderboardCrowd.Rivals => viewer != null,
            LeaderboardCrowd.Country => viewer?.Country != null,
            LeaderboardCrowd.Community => asked.Community is { } community && audience.Communities.Contains(community),
            _ => false
        };
        return isOffered ? asked! : LeaderboardFilter.Everyone;
    }

    private static bool Keeps(LeaderboardFilter filter, User? viewer, SeenPlayer player)
    {
        return player.Seen.IsYou || filter.Crowd switch
        {
            LeaderboardCrowd.Rivals => player.Seen.IsYourRival,
            LeaderboardCrowd.Country => player.User.Country == viewer?.Country,
            LeaderboardCrowd.Community => player.Seen.SharedCommunities.Contains(filter.Community!.Value),
            _ => true
        };
    }

    private static LeaderboardStanding? StandingIn(IReadOnlyList<LeaderboardRow> ranked)
    {
        for (var i = 0; i < ranked.Count; i++)
            if (ranked[i].Seen.IsYou)
                return new LeaderboardStanding(ranked[i].Place, PageOf(i));

        return null;
    }

    private static int PageOf(int index)
    {
        return index / LeaderboardPage.Size + 1;
    }
}
