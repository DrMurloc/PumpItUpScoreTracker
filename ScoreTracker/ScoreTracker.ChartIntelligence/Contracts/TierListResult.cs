using ScoreTracker.Domain.Records;

namespace ScoreTracker.ChartIntelligence.Contracts
{
    [ExcludeFromCodeCoverage]
    public sealed record TierListResult(IReadOnlyList<SongTierListEntry> Entries, bool IsProvisionalFallback,
        int PeerCount = 0, IReadOnlyDictionary<Guid, int>? Appearances = null)
    {
    }
}
