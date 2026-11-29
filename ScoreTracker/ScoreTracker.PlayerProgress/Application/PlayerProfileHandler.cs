using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class PlayerProfileHandler : IRequestHandler<GetPlayerProfileQuery, PlayerProfileRecord?>
{
    private readonly IChartRepository _charts;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IPlayerStatsReader _playerStats;
    private readonly IScoreReader _scores;
    private readonly IUserReader _users;
    private readonly IPlayerVisibilityReader _visibility;

    public PlayerProfileHandler(IUserReader users, IPlayerVisibilityReader visibility, ICurrentUserAccessor currentUser,
        IPlayerStatsReader playerStats, IChartRepository charts, IScoreReader scores)
    {
        _users = users;
        _visibility = visibility;
        _currentUser = currentUser;
        _playerStats = playerStats;
        _charts = charts;
        _scores = scores;
    }

    public async Task<PlayerProfileRecord?> Handle(GetPlayerProfileQuery request, CancellationToken cancellationToken)
    {
        var user = await _users.GetUser(request.UserId, cancellationToken);
        if (user == null) return null;

        var viewer = _currentUser.IsLoggedIn ? _currentUser.User.Id : (Guid?)null;
        var visibility = (await _visibility.GetAudience(viewer, cancellationToken)).Describe(user.Id, user.IsPublic);
        if (!visibility.CanView) return null;

        var stats = await _playerStats.GetStats(request.Mix, request.UserId, cancellationToken);
        var charts = await _charts.GetCharts(request.Mix, null, null, null, cancellationToken);

        var passes = request.Mix.UsesLegacyScoring()
            ? (await _scores.GetBestXXAttempts(request.Mix, request.UserId, cancellationToken))
            .Where(b => b.BestAttempt != null)
            .ToDictionary(b => b.Chart.Id, b => LegacyPass(b.BestAttempt!))
            : (await _scores.GetBestScores(request.Mix, request.UserId, cancellationToken))
            .ToDictionary(s => s.ChartId,
                s => s.Score != null && !s.IsBroken
                    ? (PhoenixLetterGrade?)s.Score.Value.LetterGradeFor(request.Mix)
                    : null);

        var completion = charts
            .Where(c => c.Type.Category() != ChartTypeCategory.CoOp)
            .GroupBy(c => (
                Type: c.Type.Category().HeadType(),
                Level: (int)c.Level))
            .OrderBy(g => g.Key.Type).ThenBy(g => g.Key.Level)
            .Select(g =>
            {
                var folderPasses = g
                    .Select(c => passes.TryGetValue(c.Id, out var grade) ? grade : null)
                    .Where(grade => grade != null)
                    .Select(grade => grade!.Value)
                    .ToArray();
                return new PlayerFolderCompletionRecord(g.Key.Type, g.Key.Level, folderPasses.Length, g.Count(),
                    folderPasses.GroupBy(grade => grade).ToDictionary(x => x.Key, x => x.Count()));
            })
            .ToArray();

        return new PlayerProfileRecord(user.Id, user.Name, user.ProfileImage, user.Country, visibility,
            stats.SkillRating, stats.TotalRating, stats.SinglesRating, stats.DoublesRating,
            stats.SinglesCompetitiveLevel, stats.DoublesCompetitiveLevel,
            stats.HighestLevel, stats.ClearCount, completion);
    }

    private static PhoenixLetterGrade? LegacyPass(XXChartAttempt attempt)
    {
        if (attempt.IsBroken) return null;

        return Enum.TryParse<PhoenixLetterGrade>(attempt.LetterGrade.ToString(), out var equivalent)
            ? equivalent
            : null;
    }
}
