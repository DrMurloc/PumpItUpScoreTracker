using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Domain;

internal interface IPlayerHighlightRepository
{
    Task<bool> Add(Guid eventId, Guid userId, MixEnum mix, DateTimeOffset occurredAt, Guid? sessionId,
        IReadOnlyList<SignificantWin> wins, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlayerHighlightEntry>> GetForUsers(IReadOnlyCollection<Guid> userIds, MixEnum mix,
        int take, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlayerHighlightEntry>> GetForEvents(IReadOnlyCollection<Guid> eventIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PlayerHighlightEntry>> GetForSessions(MixEnum mix, DateTimeOffset since,
        IReadOnlyCollection<Guid> userIds, IReadOnlyCollection<Guid> eventIds, CancellationToken cancellationToken);

    Task<int> PurgeBefore(DateTimeOffset cutoff, CancellationToken cancellationToken);
}

internal sealed record PlayerHighlightEntry(
    Guid EventId,
    Guid UserId,
    MixEnum Mix,
    DateTimeOffset OccurredAt,
    Guid? SessionId,
    IReadOnlyList<SignificantWin> Wins);
