using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetJudgementSpreadsQuery(MixEnum Mix) : IQuery<IReadOnlyList<GradeJudgementSpread>?>;
