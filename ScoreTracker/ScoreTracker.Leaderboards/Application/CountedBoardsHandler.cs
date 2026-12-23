using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Leaderboards.Application;

internal sealed class CountedBoardsHandler(
        IChallengeEntryReader entries,
        IChartRepository charts,
        IUserReader users,
        IPlayerVisibilityReader visibility,
        ICurrentUserAccessor currentUser)
    : IRequestHandler<GetCountedWeeksQuery, IReadOnlyList<CountedWeek>>,
        IRequestHandler<GetCountedDaysQuery, IReadOnlyList<CountedDay>>
{
    public async Task<IReadOnlyList<CountedWeek>> Handle(GetCountedWeeksQuery request,
        CancellationToken cancellationToken)
    {
        if (!await MaySee(request.UserId, cancellationToken)) return Array.Empty<CountedWeek>();

        return CountedBoards.Weeks(request.Mix,
            await entries.GetWeeklyEntries(request.Mix, new[] { request.UserId }, cancellationToken),
            await ChartsOn(request.Mix, cancellationToken));
    }

    public async Task<IReadOnlyList<CountedDay>> Handle(GetCountedDaysQuery request,
        CancellationToken cancellationToken)
    {
        if (!await MaySee(request.UserId, cancellationToken)) return Array.Empty<CountedDay>();

        return CountedBoards.Days(request.Mix,
            await entries.GetDailyEntries(request.Mix, new[] { request.UserId }, cancellationToken),
            await ChartsOn(request.Mix, cancellationToken));
    }

    private async Task<bool> MaySee(Guid userId, CancellationToken cancellationToken)
    {
        var viewer = currentUser.IsLoggedIn ? currentUser.User.Id : (Guid?)null;
        if (userId == viewer) return true;

        var player = await users.GetUser(userId, cancellationToken);
        return player != null && (await visibility.GetAudience(viewer, cancellationToken))
            .Describe(player.Id, player.IsPublic).CanView;
    }

    private async Task<IReadOnlyDictionary<Guid, Chart>> ChartsOn(MixEnum mix, CancellationToken cancellationToken)
    {
        return (await charts.GetCharts(mix, cancellationToken: cancellationToken)).ToDictionary(c => c.Id);
    }
}
