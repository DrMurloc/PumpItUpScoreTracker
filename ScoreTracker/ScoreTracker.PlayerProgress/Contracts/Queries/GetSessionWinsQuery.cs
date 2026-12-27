using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSessionWinsQuery(
    MixEnum Mix,
    DateTimeOffset Since,
    IReadOnlyCollection<Guid> UserIds,
    IReadOnlyCollection<Guid> EventIds) : IQuery<IReadOnlyList<SessionWinsRecord>>;
