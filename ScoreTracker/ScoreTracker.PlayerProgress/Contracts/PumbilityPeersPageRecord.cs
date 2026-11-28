using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PumbilityPeersPageRecord(
    MixEnum Mix,
    ChartType? Pool,
    IReadOnlyDictionary<ChartType, PeerGroup> Peers,
    IReadOnlyList<PeerPoolEntry> Entries,
    IReadOnlyList<PeerAloneEntry> YoursAlone,
    IReadOnlyList<PeerRosterEntry> Roster,
    int PrivatePeers,
    PeerRosterEntry? You,
    IReadOnlyList<PeerPoolEntry>? Unheld = null,
    IReadOnlyDictionary<ChartType, IReadOnlyList<int>>? RarityLevels = null,
    IReadOnlySet<Guid>? Undercounted = null)
{
    public IReadOnlyList<PeerPoolEntry> UnheldCharts => Unheld ?? Array.Empty<PeerPoolEntry>();

    public IReadOnlySet<Guid> UndercountedCharts => Undercounted ?? new HashSet<Guid>();

    public IReadOnlyDictionary<ChartType, IReadOnlyList<int>> LevelsInReach =>
        RarityLevels ?? new Dictionary<ChartType, IReadOnlyList<int>>();

    public static PumbilityPeersPageRecord Empty(MixEnum mix, ChartType? pool)
    {
        return new PumbilityPeersPageRecord(mix, pool, new Dictionary<ChartType, PeerGroup>(),
            Array.Empty<PeerPoolEntry>(), Array.Empty<PeerAloneEntry>(), Array.Empty<PeerRosterEntry>(), 0, null);
    }
}

[ExcludeFromCodeCoverage]
public sealed record PeerPoolEntry(
    Guid ChartId,
    ChartType ChartType,
    int Holders,
    int PeerCount,
    int Points,
    TierListCategory Tier,
    int Order,
    int Scored,
    int? MyPoolRank,
    PhoenixScore? MyScore,
    PhoenixPlate? MyPlate,
    double? MyPercentile,
    PhoenixScore? Projected)
{
    public double Share => PeerCount == 0 ? 0 : Points / (PeerCount * (double)PoolVote);

    public const int PoolVote = PumbilityPeerPools.PoolSize * (PumbilityPeerPools.PoolSize + 1) / 2;
}

[ExcludeFromCodeCoverage]
public sealed record PeerAloneEntry(Guid ChartId, ChartType ChartType, int MyPoolRank, PhoenixScore Score,
    PhoenixPlate? Plate, double Value);

[ExcludeFromCodeCoverage]
public sealed record PeerRosterEntry(
    User? User,
    double Total,
    int? RungIndex,
    double SinglesLevel,
    double DoublesLevel,
    IReadOnlySet<ChartType> PeerFor,
    IReadOnlyDictionary<ChartType, int> Overlap,
    string? BoardTag = null);
