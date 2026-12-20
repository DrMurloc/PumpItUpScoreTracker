using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MixScoreCount(MixEnum Mix, int ScoreCount, bool IsPrimary);
