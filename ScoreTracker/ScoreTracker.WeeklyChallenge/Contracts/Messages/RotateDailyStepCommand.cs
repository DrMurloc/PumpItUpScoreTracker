using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.WeeklyChallenge.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record RotateDailyStepCommand(MixEnum Mix = MixEnum.Phoenix);
