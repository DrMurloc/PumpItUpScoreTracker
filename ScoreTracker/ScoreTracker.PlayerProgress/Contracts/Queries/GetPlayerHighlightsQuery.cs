using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerHighlightsQuery(
    IReadOnlyCollection<Guid> UserIds,
    MixEnum Mix,
    int Take) : IQuery<IEnumerable<PlayerHighlightRecord>>;
