using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Domain;

internal interface IScorePopulationRepository
{
    Task<CalculatorScores?> GetLastMeasured(MixEnum mix, CancellationToken cancellationToken);
    Task<MixBests> ReadBests(MixEnum mix, CancellationToken cancellationToken);
    Task Keep(MixEnum mix, CalculatorScores scores, DateTimeOffset measuredAt, CancellationToken cancellationToken);
}

internal sealed record CalculatorScores(IReadOnlyList<LevelScorePopulation> Population,
    IReadOnlyList<GradeJudgementSpread> Spreads);

internal sealed record MixBests(IReadOnlyList<LevelScorePopulation> ByLevel, IReadOnlyList<JudgedBest> Judged);

internal sealed record JudgedBest(int Score, int Perfects, int Greats, int Goods, int Bads, int Misses,
    int? MaxCombo);
