using MediatR;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class
    GetXXBestChartAttemptsHandler : IRequestHandler<GetXXBestChartAttemptsQuery,
        IEnumerable<BestXXChartAttempt>>
{
    private readonly IXXChartAttemptRepository _chartAttemptRepository;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IUserReader _users;
    private readonly IPlayerVisibilityReader _visibility;

    public GetXXBestChartAttemptsHandler(IXXChartAttemptRepository chartAttemptRepository, IUserReader users,
        IPlayerVisibilityReader visibility, ICurrentUserAccessor currentUser)
    {
        _chartAttemptRepository = chartAttemptRepository;
        _users = users;
        _visibility = visibility;
        _currentUser = currentUser;
    }

    public async Task<IEnumerable<BestXXChartAttempt>> Handle(GetXXBestChartAttemptsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await MaySee(request.UserId, cancellationToken)) return Array.Empty<BestXXChartAttempt>();

        return await _chartAttemptRepository.GetBestAttempts(request.UserId, request.Mix, cancellationToken);
    }

    private async Task<bool> MaySee(Guid userId, CancellationToken cancellationToken)
    {
        var viewer = _currentUser.IsLoggedIn ? _currentUser.User.Id : (Guid?)null;
        if (userId == viewer) return true;

        var player = await _users.GetUser(userId, cancellationToken);
        return player != null && (await _visibility.GetAudience(viewer, cancellationToken))
            .Describe(player.Id, player.IsPublic).CanView;
    }
}
