namespace ScoreTracker.PlayerProgress.Contracts;

public enum RecommendationLevelMode
{
    Dynamic,

    Static
}

public enum RecommendationLevelBasis
{
    ChartLevel,

    ScoringLevel
}

[ExcludeFromCodeCoverage]
public sealed record RecommendationLevelWindow(
    RecommendationLevelMode Mode,
    int SpreadBelow,
    int SpreadAbove,
    int MinLevel,
    int MaxLevel,
    RecommendationLevelBasis Basis)
{
    public static RecommendationLevelWindow Dynamic(int spreadBelow, int spreadAbove,
        RecommendationLevelBasis basis = RecommendationLevelBasis.ChartLevel)
    {
        return new RecommendationLevelWindow(RecommendationLevelMode.Dynamic, spreadBelow, spreadAbove, 0, 0, basis);
    }

    public static RecommendationLevelWindow Static(int minLevel, int maxLevel,
        RecommendationLevelBasis basis = RecommendationLevelBasis.ChartLevel)
    {
        return new RecommendationLevelWindow(RecommendationLevelMode.Static, 0, 0, minLevel, maxLevel, basis);
    }
}
