using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Contracts;

[ExcludeFromCodeCoverage]
public sealed record XxJudgements(
    StepCount Perfects,
    StepCount Greats,
    StepCount Goods,
    StepCount Bads,
    StepCount Misses,
    StepCount MaxCombo);
