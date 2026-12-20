using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public sealed record BrokenRecordCount(MixEnum Mix, int Count);
