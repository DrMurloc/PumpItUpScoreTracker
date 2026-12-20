using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Domain;

internal interface IScoreSessionRepository
{
    Task Open(Guid id, Guid userId, MixEnum mix, string source, string? accountTag, string? cardId,
        DateTimeOffset startedAt, CancellationToken cancellationToken = default);

    Task Touch(Guid id, DateTimeOffset at, int newCount, int upscoreCount,
        CancellationToken cancellationToken = default);

    Task SetCounts(Guid id, DateTimeOffset at, int newCount, int upscoreCount,
        CancellationToken cancellationToken = default);

    Task MarkProcessed(Guid id, DateTimeOffset at, CancellationToken cancellationToken = default);

    Task<ScoreSessionRecord?> Get(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ScoreSessionRecord>> ListFor(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ScoreSessionRecord>> ListLatestPerUser(CancellationToken cancellationToken = default);

    Task Delete(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OpenSitting>> GetOpenSittings(Guid userId, MixEnum mix, DateTimeOffset activeSince,
        CancellationToken cancellationToken = default);

    Task TouchArrival(Guid id, DateTimeOffset at, CancellationToken cancellationToken = default);

    Task<DateTimeOffset?> GetLastPlayedAt(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ScoreSessionRecord>> ListOverdueSittings(IReadOnlyCollection<MixEnum> mixes,
        DateTimeOffset quietSince, int take, CancellationToken cancellationToken = default);
}
