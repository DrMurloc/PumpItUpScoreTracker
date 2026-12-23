using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Leaderboards.Application;

internal sealed class LeaderboardHandler(
        MixStandingsReader standings,
        IPlayerVisibilityReader visibility,
        ICurrentUserAccessor currentUser)
    : IRequestHandler<GetLeaderboardQuery, LeaderboardPage>,
        IRequestHandler<GetLeaderboardsOverviewQuery, LeaderboardsOverview>,
        IRequestHandler<GetNumberCardsQuery, NumberCards>,
        IRequestHandler<GetPlayerStandingsQuery, PlayerStandings>
{
    private const int PlayersOnACard = 3;

    public async Task<LeaderboardPage> Handle(GetLeaderboardQuery request, CancellationToken cancellationToken)
    {
        var viewer = currentUser.IsLoggedIn ? currentUser.User : null;
        var audience = await visibility.GetAudience(viewer?.Id, cancellationToken);
        var mix = await standings.Read(request.Mix, cancellationToken);
        var seen = mix.SeenBy(audience);

        var boards = LeaderboardKinds.On(request.Mix, mix);
        var numbers = LeaderboardKinds.NumbersOn(request.Mix);
        var board = request.Board is { } asked && boards.Concat(numbers).Contains(asked) ? asked : boards[0];
        var filter = OfferedTo(viewer, audience, request.Filter);
        var ranked = board.Rank(seen.Where(p => Keeps(filter, viewer, p)));
        if (filter != LeaderboardFilter.Everyone)
            ranked = ranked.Select(r => r with { PlaceOnMonday = null }).ToArray();

        var found = FoundRows<LeaderboardRow>.In(ranked, r => r.Player.Name, request.Find, request.Page);
        return new LeaderboardPage(
            SummaryOf(request.Mix, mix, seen),
            boards, board, filter, found.Rows, ranked.Count, found.Page, found.Pages, StandingIn(ranked),
            viewer?.Country, audience.Communities, mix.SoFar)
        {
            Numbers = numbers,
            Yours = seen.FirstOrDefault(p => p.Seen.IsYou)?.Figures
        };
    }

    public async Task<LeaderboardsOverview> Handle(GetLeaderboardsOverviewQuery request,
        CancellationToken cancellationToken)
    {
        var (mix, seen) = await ReadAsSeen(request.Mix, cancellationToken);
        var boards = LeaderboardKinds.WithoutPoolsOn(request.Mix, mix)
            .Select(board => new RankedBoard(board, board.Rank(seen)))
            .Where(board => board.Rows.Count > 0)
            .ToArray();
        return new LeaderboardsOverview(SummaryOf(request.Mix, mix, seen),
            boards.Select(b => new BoardInBrief(b.Board, b.Rows.Count, b.Rows[0], b.Rows.FirstOrDefault(r => r.Seen.IsYou)))
                .ToArray(),
            Climbing.SinceMonday(boards), mix.PublicPlayersTogether());
    }

    public async Task<NumberCards> Handle(GetNumberCardsQuery request, CancellationToken cancellationToken)
    {
        var (mix, seen) = await ReadAsSeen(request.Mix, cancellationToken);
        return new NumberCards(SummaryOf(request.Mix, mix, seen),
            LeaderboardKinds.NumbersOn(request.Mix).Select(number => CardOf(number, number.Rank(seen))).ToArray());
    }

    public async Task<PlayerStandings> Handle(GetPlayerStandingsQuery request, CancellationToken cancellationToken)
    {
        var (mix, seen) = await ReadAsSeen(request.Mix, cancellationToken);
        return new PlayerStandings(
            LeaderboardKinds.WithoutPoolsOn(request.Mix, mix)
                .Select(board => PlaceOf(request.UserId, board, seen))
                .Where(place => place.Place != null)
                .ToArray(),
            InNumbers(request, seen));
    }

    private PlayerInNumbers? InNumbers(GetPlayerStandingsQuery request, IReadOnlyList<SeenPlayer> seen)
    {
        var isYou = currentUser.IsLoggedIn && currentUser.User.Id == request.UserId;
        var figures = seen.FirstOrDefault(p => p.User.Id == request.UserId)?.Figures.Numbers;
        if (!isYou && figures is not { Plays: > 0 }) return null;

        var you = seen.FirstOrDefault(p => p.Seen.IsYou)?.Figures ?? new PlayerFigures();
        return new PlayerInNumbers(figures ?? new NumberFigures(), LeaderboardKinds.NumbersOn(request.Mix)
            .Select(number => PlaceOf(request.UserId, number, seen) with
            {
                Yours = isYou || !currentUser.IsLoggedIn ? null : number.FigureOf(you)
            })
            .ToArray());
    }

    private static PlayerPlace PlaceOf(Guid userId, LeaderboardKind board, IReadOnlyList<SeenPlayer> seen)
    {
        var ranked = board.Rank(seen);
        var row = ranked.FirstOrDefault(r => r.Player.Id == userId);
        return new PlayerPlace(board, row?.Place, ranked.Count, row?.Figure ?? 0);
    }

    private async Task<(MixStandings Mix, IReadOnlyList<SeenPlayer> Seen)> ReadAsSeen(MixEnum mix,
        CancellationToken cancellationToken)
    {
        var audience = await visibility.GetAudience(currentUser.IsLoggedIn ? currentUser.User.Id : null,
            cancellationToken);
        var read = await standings.Read(mix, cancellationToken);
        return (read, read.SeenBy(audience));
    }

    private static LeaderboardsSummary SummaryOf(MixEnum mix, MixStandings standings, IReadOnlyList<SeenPlayer> seen)
    {
        var boards = LeaderboardKinds.On(mix, standings).Concat(LeaderboardKinds.NumbersOn(mix)).ToArray();
        return new LeaderboardsSummary(standings.ReadAt, seen.Count(p => boards.Any(b => b.FigureOf(p.Figures) > 0)));
    }

    private static NumberCard CardOf(LeaderboardKind number, IReadOnlyList<LeaderboardRow> ranked)
    {
        var further = ranked.Skip(PlayersOnACard).ToArray();
        var leftOut = Array.FindIndex(further, r => r.Seen.IsYou);
        return new NumberCard(number, ranked.Take(PlayersOnACard).ToArray(), Math.Max(0, leftOut),
            leftOut < 0 ? null : further[leftOut]);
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
                return new LeaderboardStanding(ranked[i].Place, LeaderboardPage.PageOf(i));

        return null;
    }
}
