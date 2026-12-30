namespace ScoreTracker.SharedKernel.Enums;

public enum ScoringModel
{
    Phoenix,
    Legacy
}

public enum GradeLadder
{
    Phoenix1,
    Phoenix2,

    Rise
}

public enum AwardSet
{
    PhoenixPlates,

    RiseMarks,
    None
}

public enum PumbilityRules
{
    None,
    Phoenix,
    Phoenix2
}

public enum Platform
{
    Pad,
    Keyboard
}

public sealed record MixArt(string? BubbleFolder, string? ScoreArtFolder, bool HasHalfDoubleBubble)
{
    public static readonly MixArt Flat = new(null, null, false);
}

public sealed record MixFeatures(
    bool OfficialBoards,
    bool WeeklyBoard,
    bool MarchOfMurlocs,
    bool PhoenixCalculators,
    bool ScoresWatcher,
    bool Hardmode = false,
    bool ChabalaTierList = false,
    bool Phoenix1Carryover = false,
    bool RiseLink = false,
    bool Titles = false)
{
    public static readonly MixFeatures Phoenix = new(true, true, true, true, ScoresWatcher: false, Titles: true);
    public static readonly MixFeatures None = new(false, false, false, false, ScoresWatcher: false);
}

public sealed record MixProfile(
    ScoringModel ScoringModel,
    GradeLadder GradeLadder,
    AwardSet Awards,
    MixEnum? OfficialSite,
    Platform Platform,
    bool HasLifebarModel,
    IReadOnlyList<ChartType> ChartTypes,
    MixArt Art,
    MixFeatures Features,
    TimeSpan SittingWindow,
    PumbilityRules Pumbility,
    int? OfficialRankingDepth,
    int? OfficialChartBoardDepth = null);

public static class MixProfiles
{
    private static readonly IReadOnlyList<ChartType> EveryLegacyType = new[]
    {
        ChartType.Single, ChartType.Double, ChartType.CoOp,
        ChartType.SinglePerformance, ChartType.DoublePerformance, ChartType.HalfDouble
    };

    private static readonly IReadOnlyList<ChartType> SingleDoubleCoOp = new[]
        { ChartType.Single, ChartType.Double, ChartType.CoOp };

    private static readonly TimeSpan QuarterHourSitting = TimeSpan.FromMinutes(15);

    private static readonly TimeSpan RiseSitting = TimeSpan.FromHours(4);

    private static readonly MixProfile Legacy = new(
        ScoringModel.Legacy, GradeLadder.Phoenix1, AwardSet.None, OfficialSite: null, Platform.Pad,
        HasLifebarModel: false, EveryLegacyType, MixArt.Flat, MixFeatures.None, QuarterHourSitting,
        PumbilityRules.None, OfficialRankingDepth: null);

    private static readonly IReadOnlyDictionary<MixEnum, MixProfile> All = Build();

    public static MixProfile For(MixEnum mix)
    {
        return All.TryGetValue(mix, out var profile)
            ? profile
            : throw new ArgumentOutOfRangeException(nameof(mix), mix, "This mix has no profile");
    }

    private static IReadOnlyDictionary<MixEnum, MixProfile> Build()
    {
        var all = Enum.GetValues<MixEnum>().ToDictionary(m => m, _ => Legacy);
        all[MixEnum.XX] = Legacy with { Features = MixFeatures.None with { Titles = true } };
        all[MixEnum.Phoenix] = new MixProfile(
            ScoringModel.Phoenix, GradeLadder.Phoenix1, AwardSet.PhoenixPlates, OfficialSite: MixEnum.Phoenix,
            Platform.Pad, HasLifebarModel: true, SingleDoubleCoOp,
            new MixArt("Phoenix", null, HasHalfDoubleBubble: false),
            MixFeatures.Phoenix with { ChabalaTierList = true }, QuarterHourSitting,
            PumbilityRules.Phoenix, OfficialRankingDepth: 1000, OfficialChartBoardDepth: 100);
        all[MixEnum.Phoenix2] = new MixProfile(
            ScoringModel.Phoenix, GradeLadder.Phoenix2, AwardSet.PhoenixPlates, OfficialSite: MixEnum.Phoenix2,
            Platform.Pad, HasLifebarModel: true, SingleDoubleCoOp,
            new MixArt("Phoenix2", null, HasHalfDoubleBubble: true),
            MixFeatures.Phoenix with { Hardmode = true, Phoenix1Carryover = true, RiseLink = true },
            QuarterHourSitting, PumbilityRules.Phoenix2, OfficialRankingDepth: 7000, OfficialChartBoardDepth: 300);
        all[MixEnum.Rise] = new MixProfile(
            ScoringModel.Phoenix, GradeLadder.Rise, AwardSet.RiseMarks, OfficialSite: null, Platform.Keyboard,
            HasLifebarModel: false, new[] { ChartType.Single, ChartType.HalfDouble },
            new MixArt("Phoenix2", "Rise", HasHalfDoubleBubble: true),
            MixFeatures.None with { ScoresWatcher = true, WeeklyBoard = true, Titles = true }, RiseSitting, PumbilityRules.Phoenix2,
            OfficialRankingDepth: null);
        all[MixEnum.RiseArcade] = new MixProfile(
            ScoringModel.Phoenix, GradeLadder.Phoenix2, AwardSet.PhoenixPlates, OfficialSite: null,
            Platform.Keyboard, HasLifebarModel: false, new[] { ChartType.Single, ChartType.Double },
            new MixArt("Phoenix2", null, HasHalfDoubleBubble: true),
            MixFeatures.None with { ScoresWatcher = true, WeeklyBoard = true, Titles = true }, RiseSitting, PumbilityRules.Phoenix2,
            OfficialRankingDepth: null);
        return all;
    }
}
