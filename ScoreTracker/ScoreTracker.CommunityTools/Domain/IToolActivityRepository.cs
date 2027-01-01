using ScoreTracker.CommunityTools.Contracts;

namespace ScoreTracker.CommunityTools.Domain;

internal interface IToolActivityRepository
{
    Task Record(Guid toolId, ToolActivityKind kind, DateTimeOffset at, string? detail = null,
        CancellationToken cancellationToken = default);

    Task Increment(Guid toolId, ToolActivityKind kind, DateTimeOffset at, string? detail = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ToolActivityRecord>> GetRecent(Guid toolId, int limit,
        CancellationToken cancellationToken = default);

    Task<int> SumAllTime(Guid toolId, ToolActivityKind kind, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ToolHealthRecord>> GetDaysOfAllTools(DateOnly since, DateTimeOffset firstTriesLostBefore, CancellationToken cancellationToken = default);

    Task Prune(DateTimeOffset before, CancellationToken cancellationToken = default);
}
