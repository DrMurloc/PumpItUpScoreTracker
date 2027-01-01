using MediatR;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.CommunityTools.Application;

internal sealed class ToolHealthHandler(IToolActivityRepository activity, IToolRepository tools, ICurrentUserAccessor currentUser, IDateTimeOffsetAccessor clock)
    : IRequestHandler<GetToolHealthQuery, IReadOnlyList<ToolHealthRecord>>
{
    private const int TwoWeeks = 14;

    private static readonly TimeSpan AFirstTryIsLostAfter = TimeSpan.FromDays(1);

    public async Task<IReadOnlyList<ToolHealthRecord>> Handle(GetToolHealthQuery request, CancellationToken cancellationToken)
    {
        if (!currentUser.User.IsAdmin) return [];
        var first = DateOnly.FromDateTime(clock.Now.UtcDateTime).AddDays(1 - TwoWeeks);
        var all = await activity.GetDaysOfAllTools(first, clock.Now - AFirstTryIsLostAfter, cancellationToken);
        var players = request.WithPlayers ? await tools.CountPlayersOf(all.Select(tool => tool.Id).ToArray(), cancellationToken) : new Dictionary<Guid, int>();
        return all.Select(tool => tool with
        {
            Players = players.GetValueOrDefault(tool.Id),
            Days = Enumerable.Range(0, TwoWeeks).Select(first.AddDays).Select(day => tool.Days.FirstOrDefault(each => each.Day == day) ?? new ToolDayRecord(day, 0, 0, 0, 0, null)).ToArray()
        }).ToArray();
    }
}
