namespace ScoreTracker.PlayerProgress.Contracts;

public enum RecommendationCategory
{
    PushLevel,
    SkillTitles,
    PushPGs,
    ImproveTop50,
    RevisitOldScores,
    FillScores,
    WeeklyCharts,

    PushPumbility,

    HotStreak,

    ToDo
}

[ExcludeFromCodeCoverage]
public static class RecommendationCategories
{
    public const string SkillTitles = "Skill Title Charts";
    public const string PushPGs = "Push PGs";
    public const string ImproveTop50 = "Improve Your Top 50";
    public const string RevisitOldScores = "Revisit Old Scores";
    public const string FillScores = "Fill Scores";
    public const string WeeklyCharts = "Weekly Charts";
    public const string PushPumbility = "Pumbility Push";
    public const string HotStreak = "Hot Streak";
    public const string ToDo = "To Do";
}
