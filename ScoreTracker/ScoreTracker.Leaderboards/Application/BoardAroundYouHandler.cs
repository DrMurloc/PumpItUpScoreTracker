using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.Leaderboards.Domain;

namespace ScoreTracker.Leaderboards.Application;

internal sealed class BoardAroundYouHandler(
        MixStandingsReader standings,
        IPlayerVisibilityReader visibility,
        ICurrentUserAccessor currentUser)
    : IRequestHandler<GetBoardAroundYouQuery, BoardAroundYou>
{
    private const int PlayersOnASide = 2;

    public async Task<BoardAroundYou> Handle(GetBoardAroundYouQuery request, CancellationToken cancellationToken)
    {
        var you = currentUser.User.Id;
        var own = await visibility.GetAudience(you, cancellationToken);
        var mix = await standings.Read(request.Mix, cancellationToken);
        var board = LeaderboardKinds.On(request.Mix, mix)[0];

        var eyes = own.Lend(request.Eyes);
        var others = mix.SeenBy(eyes).Where(p => p.User.Id != you).ToArray();
        var yourself = mix.SeenBy(own).FirstOrDefault(p => p.Seen.IsYou);

        var withYou = board.Rank(yourself == null ? others : others.Append(yourself));
        var above = withYou.TakeWhile(r => r.Player.Id != you).ToArray();
        var yours = withYou.Skip(above.Length).FirstOrDefault();
        var seesYou = eyes.Describe(you, request.IsPublic).CanView;
        var below = seesYou ? withYou.Skip(above.Length + 1) : board.Rank(others).Skip(above.Length);

        return new BoardAroundYou(above.TakeLast(PlayersOnASide).ToArray(), below.Take(PlayersOnASide).ToArray(),
            seesYou, yours?.Place, yourself?.Figures ?? new PlayerFigures(), own.Communities);
    }
}
