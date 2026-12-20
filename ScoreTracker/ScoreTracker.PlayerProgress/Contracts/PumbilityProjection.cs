using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PumbilityProjection(
    IReadOnlyDictionary<Guid, PhoenixScore> ExpectedScores,
    IReadOnlyDictionary<Guid, double> ProjectedGains,
    IReadOnlyDictionary<Guid, TierListCategory> ChartDifficulty,
    IReadOnlyDictionary<ChartType, PeerGroup>? Peers = null);
