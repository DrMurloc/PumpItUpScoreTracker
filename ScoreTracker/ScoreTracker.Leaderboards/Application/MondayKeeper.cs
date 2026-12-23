using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Application;

internal sealed class MondayKeeper(
    MixStandingsReader standings,
    ILeaderboardMondayRepository mondays,
    IDateTimeOffsetAccessor dateTime)
{
    public async Task Keep(MixEnum mix, CancellationToken cancellationToken)
    {
        var today = PlayDay.Of(dateTime.Now);
        var monday = PlayWeek.Of(today);
        var kept = await mondays.GetMonday(mix, cancellationToken);
        if (kept == null ? today != monday : kept >= monday) return;

        var now = await standings.ReadNow(mix, cancellationToken);
        await mondays.Replace(mix, monday, LeaderboardKinds.On(mix, now)
            .SelectMany(board => now.Players.Select(p => new MondayFigure(p.User.Id, board, board.FigureOf(p.Figures))))
            .Where(figure => figure.Value > 0)
            .ToArray(), cancellationToken);
    }
}
