using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Domain;

internal static class JudgementSpreads
{
    public static IReadOnlyList<GradeJudgementSpread> Of(IReadOnlyList<JudgedBest> judged, MixEnum mix)
    {
        return judged
            .Select(best => new
            {
                Best = best,
                Notes = best.Perfects + best.Greats + best.Goods + best.Bads + best.Misses
            })
            .Where(x => x.Notes > 0)
            .GroupBy(x => ((PhoenixScore)Math.Clamp(x.Best.Score, 0, 1_000_000)).LetterGradeFor(mix))
            .Select(band =>
            {
                var withCombo = band.Where(x => x.Best.MaxCombo != null).ToArray();
                return new GradeJudgementSpread(
                    band.Key,
                    band.Count(),
                    band.Average(x => x.Best.Perfects * 1000.0 / x.Notes),
                    band.Average(x => x.Best.Greats * 1000.0 / x.Notes),
                    band.Average(x => x.Best.Goods * 1000.0 / x.Notes),
                    band.Average(x => x.Best.Bads * 1000.0 / x.Notes),
                    band.Average(x => x.Best.Misses * 1000.0 / x.Notes),
                    withCombo.Length == 0
                        ? 0
                        : withCombo.Average(x => x.Best.MaxCombo!.Value * 1000.0 / x.Notes),
                    withCombo.Length);
            })
            .OrderByDescending(spread => (int)spread.Grade.GetMinimumScoreFor(mix))
            .ToArray();
    }
}
