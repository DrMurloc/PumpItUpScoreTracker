using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record PumbilityTierListRecord(Guid ChartId, int Appearances, TierListCategory Category, int Order);

[ExcludeFromCodeCoverage]
public sealed record PumbilityTierListFolder(IReadOnlyList<PumbilityTierListRecord> Entries, int PeerCount);
