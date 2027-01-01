using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Domain;

internal interface IImportResultRepository
{
    Task<Guid> Open(Guid userId, MixEnum mix, ImportKind kind, string? cardId, DateTimeOffset startedAt,
        CancellationToken cancellationToken = default);

    Task Close(Guid id, DateTimeOffset finishedAt, ImportOutcome outcome, int? scoreCount,
        CancellationToken cancellationToken = default);

    Task AttachSession(Guid id, Guid sessionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ImportAttemptRecord>> GetRecent(Guid userId, int take,
        CancellationToken cancellationToken = default);

    Task<ImportAttemptRecord?> GetLast(Guid userId, MixEnum mix, CancellationToken cancellationToken = default);

    Task<int> CloseAbandoned(DateTimeOffset startedBefore, DateTimeOffset at,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ImportRunForRecovery>> GetUnfinishedStartedBetween(DateTimeOffset from,
        DateTimeOffset before, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ImportRunForRecovery>> GetFailedSince(DateTimeOffset since,
        CancellationToken cancellationToken = default);

    Task MarkInterrupted(Guid id, DateTimeOffset finishedAt, CancellationToken cancellationToken = default);

    Task<ImportAttemptRecord?> GetUnacknowledgedInterrupted(Guid userId,
        CancellationToken cancellationToken = default);

    Task Acknowledge(Guid id, DateTimeOffset at, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<(DateOnly Day, ImportOutcome Outcome, int Count)>> CountByDay(DateOnly since, CancellationToken cancellationToken = default);
}

internal sealed record ImportRunForRecovery(Guid Id, Guid UserId, Guid? SessionId, DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt);
