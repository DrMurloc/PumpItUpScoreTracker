using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public static class FolderTitleTrack
{
    private static double PgCeilingFor(ScoringConfiguration config, ChartType type)
    {
        return config.LetterGradeModifierFor(PhoenixLetterGrade.SSSPlus, type)
               + config.PlateModifierFor(PhoenixPlate.PerfectGame, type);
    }

    public static bool HasTitleProgress(
        MixEnum mix, ChartType folderType, DifficultyLevel folderLevel,
        IDictionary<Guid, Chart> allCharts,
        IDictionary<Guid, RecordedPhoenixScore> scores)
    {
        if (!mix.UsesPhoenix2Pumbility()) return false;
        if (folderType != PumbilityPools.SinglesOn(mix) && folderType != PumbilityPools.DoublesOn(mix)) return false;
        if ((int)folderLevel < 10) return false;

        var pool = folderType == PumbilityPools.SinglesOn(mix) ? PumbilityPool.Singles : PumbilityPool.Doubles;
        var ladder = PumbilityLadders.For(mix, pool);
        if (ladder.Count == 0) return false;

        var config = ScoringConfiguration.PumbilityScoring(mix, false);

        var contributions = new List<double>();
        foreach (var (chartId, score) in scores)
        {
            if (score.Score == null || !allCharts.TryGetValue(chartId, out var chart)) continue;
            if (chart.Type != folderType) continue;
            var value = config.GetScore(chart.Type, chart.Level, score.Score.Value,
                score.Plate ?? PhoenixPlate.RoughGame, score.IsBroken);
            if (value > 0) contributions.Add(value);
        }

        var poolSorted = contributions.OrderByDescending(v => v).ToArray();
        var poolValue = poolSorted.Take(50).Sum();
        var floor = poolSorted.Length >= 50 ? poolSorted[49] : 0.0;

        if (ladder.All(t => t.CompletionRequired <= poolValue)) return false;

        var effLevel = folderType == ChartType.Single
            ? Math.Min((int)folderLevel + 1, (int)DifficultyLevel.Max)
            : (int)folderLevel;
        var effBase = ScoringConfiguration.Phoenix2BaseRating(DifficultyLevel.From(effLevel));
        return effBase * PgCeilingFor(config, folderType) > floor;
    }
}
