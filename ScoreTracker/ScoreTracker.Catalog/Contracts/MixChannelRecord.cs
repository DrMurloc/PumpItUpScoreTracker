using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MixChannelRecord(MixEnum Mix, Channel Channel, int SongCount, int ChartCount);
