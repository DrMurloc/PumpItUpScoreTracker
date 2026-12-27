using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed record TheirPart(IReadOnlyDictionary<MixEnum, BestPass[]> BestPasses, YearForOthers? Year)
{
    public static TheirPart Of(PlayerScores scores, YearForOthers? year)
    {
        return new TheirPart(scores.Mixes.ToDictionary(mix => mix.Key, mix => mix.Value.PassedCharts.Values
            .Where(passed => passed.BestScore != null)
            .Select(passed => new BestPass(passed.Chart.Id, passed.BestScore!.Value)).ToArray()), year);
    }
}

internal readonly record struct BestPass(Guid ChartId, int Score);
