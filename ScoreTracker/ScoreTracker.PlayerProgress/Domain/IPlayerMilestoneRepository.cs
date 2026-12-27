using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Domain;

internal interface IPlayerMilestoneRepository
{
    Task Append(MixEnum mix, Guid userId, IEnumerable<PlayerMilestoneWrite> milestones,
        CancellationToken cancellationToken);

    Task<IEnumerable<PlayerMilestoneRecord>> GetMilestones(MixEnum mix, Guid userId, DateTimeOffset since,
        DateTimeOffset until, CancellationToken cancellationToken);

    Task<bool> HasMilestone(MixEnum mix, Guid userId, MilestoneKind kind, CancellationToken cancellationToken);

    Task<IEnumerable<PlayerMilestoneRecord>> GetMilestonesBySessions(Guid userId, IEnumerable<Guid> sessionIds,
        CancellationToken cancellationToken);

    Task<IEnumerable<(Guid UserId, MixEnum Mix, PlayerMilestoneRecord Record)>> GetFeedMilestonesSince(
        DateTimeOffset since, CancellationToken cancellationToken);

    Task<IReadOnlyList<SessionMilestoneSum>> GetSessionSums(MixEnum mix, DateTimeOffset since,
        IReadOnlyCollection<MilestoneKind> kinds, IReadOnlyCollection<string> titlesLeftOut,
        CancellationToken cancellationToken);
}

internal sealed record PlayerMilestoneWrite(
    MilestoneKind Kind,
    Guid? SessionId,
    DateTimeOffset OccurredAt,
    double? OldValue = null,
    double? NewValue = null,
    string? Title = null,
    string? Detail = null);

internal sealed record SessionMilestoneSum(
    Guid UserId,
    Guid SessionId,
    MilestoneKind Kind,
    int Titles,
    int Details,
    double Rose,
    double From,
    double To);
