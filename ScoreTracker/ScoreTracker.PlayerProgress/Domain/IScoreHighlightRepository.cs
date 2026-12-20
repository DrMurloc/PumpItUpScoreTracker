using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Domain;

internal interface IScoreHighlightRepository
{
    Task UpsertFlags(MixEnum mix, Guid userId, IEnumerable<ScoreHighlightWrite> highlights,
        CancellationToken cancellationToken);

    Task<IEnumerable<ScoreHighlightRecord>> GetHighlights(MixEnum mix, Guid userId, DateTimeOffset since,
        DateTimeOffset until, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreHighlightRecord>> GetNewestHighlights(MixEnum mix, Guid userId, HighlightFlags flags,
        DateTimeOffset? since, int count, CancellationToken cancellationToken);

    Task<IEnumerable<ScoreHighlightRecord>> GetHighlightsBySessions(Guid userId, IEnumerable<Guid> sessionIds,
        CancellationToken cancellationToken);

    Task<IEnumerable<(Guid UserId, MixEnum Mix, ScoreHighlightRecord Record)>> GetHighlightsSince(
        DateTimeOffset since, CancellationToken cancellationToken);
}

internal sealed record ScoreHighlightWrite(
    Guid ChartId,
    Guid? SessionId,
    DateTimeOffset OccurredAt,
    HighlightFlags Flags,
    int Level,
    double? ScoringLevel,
    HighlightDetail? Detail = null);
