using MudBlazor;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.HomeWidgets;

namespace ScoreTracker.Web.Services.HomeDashboard;

public static class WidgetRegistry
{
    private static readonly WidgetDescriptor[] Descriptors =
    {
        new("competitive-level",
            "Competitive Level",
            "Competitive Level over time for your selected mixes.",
            WidgetCategory.Progress,
            Icons.Material.Filled.ShowChart,
            new[] { SizePreset.TwoByTwo, SizePreset.ThreeByTwo, SizePreset.ThreeByThree },
            SizePreset.TwoByTwo,
            Enum.GetValues<MixEnum>().Where(m => !m.UsesLegacyScoring()).ToArray(),
            typeof(CompetitiveLevelWidget),
            typeof(CompetitiveLevelConfigPanel),
            typeof(CompetitiveLevelConfig),
            RefreshOnStatsUpdate: true),
        new("pumbility",
            "Account Stats",
            "Your Pumbility and competitive level, plus your closest matches.",
            WidgetCategory.Progress,
            Icons.Material.Filled.Leaderboard,
            new[] { SizePreset.OneByOne, SizePreset.OneByTwo, SizePreset.OneByThree },
            SizePreset.OneByTwo,
            Enum.GetValues<MixEnum>().Where(m => m.HasPumbility()).ToArray(),
            typeof(PumbilityWidget),
            typeof(PumbilityConfigPanel),
            typeof(PumbilityConfig),
            RefreshOnStatsUpdate: true),
        new("weekly-challenge",
            "Weekly Charts",
            "This week's board and your placements.",
            WidgetCategory.Compete,
            Icons.Material.Filled.EmojiEvents,
            new[] { SizePreset.OneByOne, SizePreset.TwoByOne, SizePreset.OneByTwo },
            SizePreset.OneByOne,
            Enum.GetValues<MixEnum>().Where(m => m.HasWeeklyBoard()).ToArray(),
            typeof(WeeklyWidget),
            typeof(WeeklyConfigPanel),
            typeof(WeeklyConfig),
            RefreshOnScoreImport: true),
        new("community-highlights",
            "Highlights feed",
            "Recent big wins from the communities you pick, and optionally your rivals.",
            WidgetCategory.Compete,
            Icons.Material.Filled.Groups,
            new[]
            {
                SizePreset.OneByTwo, SizePreset.TwoByOne, SizePreset.ThreeByOne, SizePreset.FourByOne,
                SizePreset.TwoByTwo, SizePreset.OneByThree
            },
            SizePreset.TwoByTwo,
            new[] { MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade },
            typeof(CommunityHighlightsWidget),
            typeof(CommunityHighlightsConfigPanel),
            typeof(CommunityHighlightsConfig),
            DrawerPresets: new[]
            {
                new WidgetDrawerPreset("Highlights feed",
                    "Recent big wins from the communities you pick.",
                    WidgetConfigJson.Write(new CommunityHighlightsConfig())),
                new WidgetDrawerPreset("Rivals feed",
                    "Recent big wins from the players you rival.",
                    WidgetConfigJson.Write(new CommunityHighlightsConfig
                    {
                        IncludeCommunities = false,
                        IncludeRivals = true
                    }))
            },
            DynamicNameKey: json =>
            {
                var config = WidgetConfigJson.Read<CommunityHighlightsConfig>(json);
                return config is { IncludeCommunities: false, IncludeRivals: true }
                    ? "Rivals feed"
                    : null;
            }),
        new("daily-step",
            "Daily Step",
            "Today's shared chart, plus a weekly Limbo Day.",
            WidgetCategory.Compete,
            Icons.Material.Filled.Today,
            new[] { SizePreset.OneByOne, SizePreset.OneByTwo, SizePreset.OneByThree },
            SizePreset.OneByOne,
            Enum.GetValues<MixEnum>().Where(m => m.HasWeeklyBoard()).ToArray(),
            typeof(DailyStepWidget),
            typeof(DailyStepConfigPanel),
            typeof(DailyStepConfig),
            RefreshOnScoreImport: true),
        new("folder-levels",
            "Folder Levels",
            "How far through your folders you are, and how well.",
            WidgetCategory.Progress,
            Icons.Material.Filled.Folder,
            new[]
            {
                SizePreset.OneByOne, SizePreset.TwoByOne, SizePreset.TwoByTwo, SizePreset.TwoByThree
            },
            SizePreset.TwoByTwo,
            Enum.GetValues<MixEnum>().Where(m => !m.UsesLegacyScoring()).ToArray(),
            typeof(FolderLevelsWidget),
            typeof(FolderLevelsConfigPanel),
            typeof(FolderLevelsConfig),
            RefreshOnScoreImport: true),
        new("suggested-charts",
            "Suggested Charts",
            "Charts picked for you, tuned by goal.",
            WidgetCategory.Play,
            Icons.Material.Filled.Recommend,
            new[]
            {
                SizePreset.OneByTwo, SizePreset.OneByThree, SizePreset.TwoByOne,
                SizePreset.ThreeByOne, SizePreset.FourByOne, SizePreset.TwoByTwo
            },
            SizePreset.OneByTwo,
            Enum.GetValues<MixEnum>().Where(m => !m.UsesLegacyScoring()).ToArray(),
            typeof(SuggestedChartsWidget),
            typeof(SuggestedChartsConfigPanel),
            typeof(SuggestedChartsConfig),
            DrawerPresets: new[]
            {
                new WidgetDrawerPreset("Suggested · Title Hunt",
                    "Charts toward your next title, plus skill titles one SSS away.",
                    WidgetConfigJson.Write(new SuggestedChartsConfig { Goal = SuggestedGoal.TitleHunt })),
                new WidgetDrawerPreset("Suggested · Score Push",
                    "Closest PGs, top-50 picks, and old scores due a revisit.",
                    WidgetConfigJson.Write(new SuggestedChartsConfig { Goal = SuggestedGoal.ScorePush })),
                new WidgetDrawerPreset("Suggested · Fill Gaps",
                    "Approachable unpassed charts around your level.",
                    WidgetConfigJson.Write(new SuggestedChartsConfig
                    {
                        Goal = SuggestedGoal.FillGaps,
                        LevelMode = SuggestedLevelMode.Dynamic,
                        SpreadBelow = 3,
                        SpreadAbove = 0
                    })),
                new WidgetDrawerPreset("Suggested · Pumbility Push",
                    "The biggest Pumbility gains available to you right now.",
                    WidgetConfigJson.Write(new SuggestedChartsConfig { Goal = SuggestedGoal.PumbilityPush })),
                new WidgetDrawerPreset("Suggested · Hot Streak",
                    "More charts like the recent plays you crushed against your Peers.",
                    WidgetConfigJson.Write(new SuggestedChartsConfig { Goal = SuggestedGoal.HotStreak })),
                new WidgetDrawerPreset("To Do",
                    "Charts from your To Do list.",
                    WidgetConfigJson.Write(new SuggestedChartsConfig { Goal = SuggestedGoal.ToDo }))
            },
            DynamicNameKey: configJson =>
                WidgetConfigJson.Read<SuggestedChartsConfig>(configJson).Goal switch
                {
                    SuggestedGoal.ScorePush => "Suggested · Score Push",
                    SuggestedGoal.FillGaps => "Suggested · Fill Gaps",
                    SuggestedGoal.PumbilityPush => "Suggested · Pumbility Push",
                    SuggestedGoal.HotStreak => "Suggested · Hot Streak",
                    SuggestedGoal.ToDo => "To Do",
                    _ => "Suggested · Title Hunt"
                },
            RefreshIcon: Icons.Material.Filled.Shuffle,
            RefreshTitleKey: "Shuffle suggestions",
            ShowRefresh: json =>
                WidgetConfigJson.Read<SuggestedChartsConfig>(json).Goal
                    is not (SuggestedGoal.HotStreak or SuggestedGoal.ToDo),
            RefreshOnScoreImport: true,
            RefreshOnStatsUpdate: true),
        new("by-level-breakdown",
            "By-Level Breakdown",
            "One configurable graph of your scores, grades, plates, or clears by level.",
            WidgetCategory.Progress,
            Icons.Material.Filled.BarChart,
            new[] { SizePreset.TwoByTwo, SizePreset.ThreeByTwo, SizePreset.FourByTwo },
            SizePreset.TwoByTwo,
            Enum.GetValues<MixEnum>(),
            typeof(ByLevelBreakdownWidget),
            typeof(ByLevelBreakdownConfigPanel),
            typeof(ByLevelBreakdownConfig),
            DrawerPresets: new[]
            {
                new WidgetDrawerPreset("Score Distribution",
                    "Score spread per level — min, quartiles, max, with the IQR shaded.",
                    WidgetConfigJson.Write(new ByLevelBreakdownConfig
                    {
                        Metric = BreakdownMetric.Score, Aggregation = BreakdownAggregation.Distribution,
                        Series = new List<DistributionSeries>
                        {
                            DistributionSeries.Min, DistributionSeries.P25, DistributionSeries.Median,
                            DistributionSeries.P75, DistributionSeries.Max
                        },
                        Band = BreakdownBand.InterQuartile, SeparateSinglesDoubles = false,
                        MinLevel = 17, MaxLevel = 23
                    })),
                new WidgetDrawerPreset("Singles vs Doubles",
                    "Your score spread per level, Singles against Doubles, the middle 50% shaded.",
                    WidgetConfigJson.Write(new ByLevelBreakdownConfig
                    {
                        Metric = BreakdownMetric.Score, Aggregation = BreakdownAggregation.Distribution,
                        SeparateSinglesDoubles = true, SeparateDisplay = SeparateDisplay.RangeIqr,
                        MinLevel = 17, MaxLevel = 23
                    })),
                new WidgetDrawerPreset("Grade Distribution",
                    "Every grade stacked per folder, with a broken / unplayed cap for the folder count.",
                    WidgetConfigJson.Write(new ByLevelBreakdownConfig
                    {
                        Metric = BreakdownMetric.LetterGrade, Aggregation = BreakdownAggregation.Breakdown,
                        Normalize = false, IncludeUnplayed = true, SeparateSinglesDoubles = false,
                        MinLevel = 17, MaxLevel = 24
                    })),
                new WidgetDrawerPreset("Plate Distribution",
                    "Every plate stacked per folder, with a broken / unplayed cap for the folder count.",
                    WidgetConfigJson.Write(new ByLevelBreakdownConfig
                    {
                        Metric = BreakdownMetric.Plate, Aggregation = BreakdownAggregation.Breakdown,
                        Normalize = false, IncludeUnplayed = true, SeparateSinglesDoubles = false,
                        MinLevel = 17, MaxLevel = 23
                    })),
                new WidgetDrawerPreset("Clear Progress",
                    "How much of every folder you've cleared, per level.",
                    WidgetConfigJson.Write(new ByLevelBreakdownConfig
                    {
                        Metric = BreakdownMetric.Pass, Aggregation = BreakdownAggregation.Breakdown,
                        SeparateSinglesDoubles = false, MinLevel = 1, MaxLevel = 28
                    })),
                new WidgetDrawerPreset("Clear Progress by Grade",
                    "How much of every folder you've cleared, coloured by the grades you hold.",
                    WidgetConfigJson.Write(new ByLevelBreakdownConfig
                    {
                        Metric = BreakdownMetric.LetterGrade, Aggregation = BreakdownAggregation.Breakdown,
                        Normalize = true, IncludeUnplayed = true, SeparateSinglesDoubles = false,
                        MinLevel = 1, MaxLevel = 28
                    })),
                new WidgetDrawerPreset("Co-Op Completion",
                    "How many co-op charts you've cleared, by player count.",
                    WidgetConfigJson.Write(new ByLevelBreakdownConfig
                    {
                        Scope = BreakdownChartScope.CoOp,
                        Metric = BreakdownMetric.Pass, Aggregation = BreakdownAggregation.Breakdown,
                        MinPlayers = 2, MaxPlayers = 5
                    }))
            },
            DynamicNameKey: configJson =>
            {
                var config = WidgetConfigJson.Read<ByLevelBreakdownConfig>(configJson);
                if (config.Scope == BreakdownChartScope.SinglesDoubles && config.SeparateSinglesDoubles
                    && config.Metric == BreakdownMetric.Score
                    && config.Aggregation == BreakdownAggregation.Distribution)
                    return "Singles vs Doubles";
                if (config.Scope == BreakdownChartScope.CoOp && config.Metric == BreakdownMetric.Pass)
                    return "Co-Op Completion";
                return ByLevelConfigRules.TitleKey(config.Metric, config.Aggregation);
            },
            RefreshOnScoreImport: true),
        new("quick-record",
            "Quick Record",
            "Record a score by hand for any chart.",
            WidgetCategory.Play,
            Icons.Material.Filled.EditNote,
            new[] { SizePreset.OneByOne },
            SizePreset.OneByOne,
            Enum.GetValues<MixEnum>(),
            typeof(QuickRecordWidget),
            typeof(QuickRecordConfigPanel),
            typeof(QuickRecordConfig)),
        new("import-scores",
            "Import Scores",
            "Import your scores from piugame.com — remembered, one tap, in the background.",
            WidgetCategory.Utility,
            Icons.Material.Filled.CloudDownload,
            new[] { SizePreset.OneByOne },
            SizePreset.OneByOne,
            Enum.GetValues<MixEnum>(),
            typeof(ImportScoresWidget),
            typeof(ImportScoresConfigPanel),
            typeof(ImportScoresConfig))
    };

    private static readonly IReadOnlyDictionary<string, WidgetDescriptor> ByTypeId =
        Descriptors.ToDictionary(d => d.TypeId, StringComparer.Ordinal);

    public static IReadOnlyList<WidgetDescriptor> All => Descriptors;

    public static WidgetDescriptor? TryGet(string typeId)
    {
        return ByTypeId.GetValueOrDefault(typeId);
    }
}
