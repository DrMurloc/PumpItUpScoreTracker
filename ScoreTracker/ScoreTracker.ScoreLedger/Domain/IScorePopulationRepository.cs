using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Domain;

internal interface IScorePopulationRepository
{
    Task<IReadOnlyList<LevelScorePopulation>> GetPopulationByLevel(MixEnum mix,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<JudgedBest>> GetJudgedBests(MixEnum mix, CancellationToken cancellationToken);
}

internal sealed record JudgedBest(int Score, int Perfects, int Greats, int Goods, int Bads, int Misses,
    int? MaxCombo);
