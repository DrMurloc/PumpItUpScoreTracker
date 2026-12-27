using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSessionGainsQuery(MixEnum Mix, DateTimeOffset Since)
    : IQuery<IReadOnlyList<SessionGainsRecord>>;
