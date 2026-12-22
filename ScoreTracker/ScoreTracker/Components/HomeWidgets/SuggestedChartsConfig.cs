using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Components.HomeWidgets;

public enum SuggestedGoal
{
    TitleHunt,

    ScorePush,

    FillGaps,

    PumbilityPush,

    HotStreak,

    ToDo
}

public enum SuggestedLookback
{
    Days30,
    Days90,
    Year1,
    AllTime
}

public enum SuggestedLevelMode
{
    Any,

    Dynamic,

    Static
}

public enum SuggestedDifficultyLens
{
    None,
    PassDifficulty,
    ScoreDifficulty
}

public sealed record SuggestedChartsConfig
{
    public SuggestedGoal Goal { get; set; } = SuggestedGoal.TitleHunt;

    public MixEnum? Mix { get; set; }

    public ChartType? ChartType { get; set; }

    public List<RecommendationCategory> DisabledCategories { get; set; } = new();

    public SuggestedLevelMode LevelMode { get; set; } = SuggestedLevelMode.Any;

    public int SpreadBelow { get; set; } = 2;

    public int SpreadAbove { get; set; } = 2;

    public int? MinLevel { get; set; }

    public int? MaxLevel { get; set; }

    public RecommendationLevelBasis LevelBasis { get; set; } = RecommendationLevelBasis.ChartLevel;

    public SuggestedDifficultyLens DifficultyLens { get; set; } = SuggestedDifficultyLens.None;

    public bool PersonalizedLens { get; set; }

    public int HotStreakPeerPercentile { get; set; } = 80;

    public SuggestedLookback HotStreakLookback { get; set; } = SuggestedLookback.Days30;

    public bool HotStreakIncludeOldScores { get; set; }

    public bool GroupBySeed { get; set; } = true;

    public bool IncludePassed { get; set; }

    public bool HardmodeOnly { get; set; }
}

public static class SuggestedGoals
{
    public static IReadOnlyList<RecommendationCategory> CategoriesFor(SuggestedGoal goal)
    {
        return goal switch
        {
            SuggestedGoal.ScorePush => new[]
            {
                RecommendationCategory.PushPGs, RecommendationCategory.ImproveTop50,
                RecommendationCategory.RevisitOldScores
            },
            SuggestedGoal.FillGaps => new[] { RecommendationCategory.FillScores },
            SuggestedGoal.PumbilityPush => new[] { RecommendationCategory.PushPumbility },
            SuggestedGoal.HotStreak => new[] { RecommendationCategory.HotStreak },
            SuggestedGoal.ToDo => new[] { RecommendationCategory.ToDo },
            _ => new[] { RecommendationCategory.PushLevel, RecommendationCategory.SkillTitles }
        };
    }

    public static IReadOnlyList<RecommendationCategory> CategoriesFor(SuggestedGoal goal, MixEnum mix)
    {
        return goal == SuggestedGoal.TitleHunt && !TitleLists.HasDifficultyTitles(mix)
            ? CategoriesFor(SuggestedGoal.PumbilityPush)
            : CategoriesFor(goal);
    }

    public static IReadOnlyList<RecommendationCategory> EffectiveCategories(SuggestedChartsConfig config,
        MixEnum mix)
    {
        var categories = CategoriesFor(config.Goal, mix);
        var enabled = categories.Where(c => !config.DisabledCategories.Contains(c)).ToArray();
        return enabled.Any() ? enabled : categories;
    }

    public static RecommendationLevelWindow? BuildWindow(SuggestedChartsConfig config)
    {
        if (config.Goal == SuggestedGoal.HotStreak) return null;
        return config.LevelMode switch
        {
            SuggestedLevelMode.Dynamic => RecommendationLevelWindow.Dynamic(
                config.SpreadBelow, config.SpreadAbove, config.LevelBasis),
            SuggestedLevelMode.Static => RecommendationLevelWindow.Static(
                config.MinLevel ?? 1, config.MaxLevel ?? DifficultyLevel.Max, config.LevelBasis),
            _ => null
        };
    }

    public static HotStreakOptions? BuildHotStreakOptions(SuggestedChartsConfig config)
    {
        if (config.Goal != SuggestedGoal.HotStreak) return null;
        return new HotStreakOptions(
            Math.Clamp(config.HotStreakPeerPercentile, 0, 99),
            config.HotStreakLookback switch
            {
                SuggestedLookback.Days90 => 90,
                SuggestedLookback.Year1 => 365,
                SuggestedLookback.AllTime => null,
                _ => 30
            },
            config.HotStreakIncludeOldScores);
    }
}
