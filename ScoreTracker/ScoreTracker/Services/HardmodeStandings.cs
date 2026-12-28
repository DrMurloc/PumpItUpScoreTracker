using MediatR;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

public static class HardmodeStandings
{
    public static async Task<HardmodeStandingRecord> OfAsync(Guid owner, IMediator mediator, FeatureGate features)
    {
        if (!features.IsOn(FeatureToggle.Leaderboards))
            return await mediator.Send(new GetHardmodeStandingQuery(MixEnum.Phoenix2, owner));

        var board = await mediator.Send(new GetLeaderboardQuery(MixEnum.Phoenix2, LeaderboardKind.Hardmode));
        var (total, held) = (board.Yours?.Hardmode ?? 0, board.Yours?.HardmodeHeld ?? 0);
        if (board is { Standing: { } standing, Yours: not null }) return new HardmodeStandingRecord(total, held, standing.Place, board.Players, 0);

        var qualifying = await mediator.Send(new GetHardmodeChartsQuery(MixEnum.Phoenix2));
        return new HardmodeStandingRecord(total, held, null, board.Players, qualifying.Count);
    }
}
