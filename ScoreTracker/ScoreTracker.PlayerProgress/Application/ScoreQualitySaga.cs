using MediatR;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class ScoreQualitySaga : IRequestHandler<GetCompetitivePlayersQuery, IEnumerable<Guid>>
{
    private readonly CohortScoreProvider _cohorts;
    private readonly IPlayerStatsReader _playerStats;
    private readonly ICurrentUserAccessor _user;

    public ScoreQualitySaga(ICurrentUserAccessor user, IPlayerStatsReader playerStats, CohortScoreProvider cohorts)
    {
        _user = user;
        _playerStats = playerStats;
        _cohorts = cohorts;
    }

    public async Task<IEnumerable<Guid>> Handle(GetCompetitivePlayersQuery request, CancellationToken cancellationToken)
    {
        var subject = request.Subject ?? (_user.IsLoggedIn ? _user.User.Id : (Guid?)null);
        if (subject == null) return Array.Empty<Guid>();
        var myStats = await _playerStats.GetStats(request.Mix, subject.Value, cancellationToken);
        var competitiveLevel = request.ChartType == ChartType.Single
            ? myStats.SinglesCompetitiveLevel
            : myStats.DoublesCompetitiveLevel;
        return await _cohorts.GetComparablePlayers(request.Mix, request.ChartType,
            CohortScoreProvider.Bucket(competitiveLevel), cancellationToken);
    }
}
