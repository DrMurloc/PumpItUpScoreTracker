using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PumbilityCohortRecord(
    Name? Band,
    int Holders,
    int BoardHolders,
    PeerLevelSpread Spread,
    PoolTypeSplit? Split,
    DateTimeOffset? BoardAsOf,
    ArchetypeSpread? Archetypes = null)
{
    public static PumbilityCohortRecord Empty { get; } =
        new(null, 0, 0, PeerLevelSpread.Empty, null, null);
}
