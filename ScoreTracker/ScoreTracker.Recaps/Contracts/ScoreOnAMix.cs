using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ScoreOnAMix(MixEnum Mix, Guid ChartId, int Score);
