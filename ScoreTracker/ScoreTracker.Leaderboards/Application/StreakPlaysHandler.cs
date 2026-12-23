using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.Leaderboards.Domain;

namespace ScoreTracker.Leaderboards.Application;

internal sealed class StreakPlaysHandler(
        IStoredScoreReader storedScores,
        IChartRepository charts,
        IDailyStepReader dailySteps,
        IUserReader users,
        ICurrentUserAccessor currentUser)
    : IRequestHandler<GetStreakPlaysQuery, IReadOnlyList<StreakPlay>>
{
    public async Task<IReadOnlyList<StreakPlay>> Handle(GetStreakPlaysQuery request,
        CancellationToken cancellationToken)
    {
        var viewer = currentUser.IsLoggedIn ? currentUser.User.Id : (Guid?)null;
        var player = await users.GetUser(request.UserId, cancellationToken);
        if (player == null || !player.ShowsNumbersTo(viewer)) return Array.Empty<StreakPlay>();

        var stored = await storedScores.GetStoredScores(request.Mix, player.Id, cancellationToken);
        var facts = new MixFacts(request.Mix,
            await charts.GetCharts(request.Mix, cancellationToken: cancellationToken),
            Array.Empty<HoldTickChartStat>(), await dailySteps.GetLimboDays(request.Mix, cancellationToken));
        return TopGradeStreak.Longest(stored.Plays, facts)
            .Select(play => new StreakPlay(play.ChartId, play.Score!.Value))
            .ToArray();
    }
}
