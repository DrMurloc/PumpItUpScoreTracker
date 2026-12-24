using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record MeasureCalculatorScoresCommand(MixEnum Mix);
