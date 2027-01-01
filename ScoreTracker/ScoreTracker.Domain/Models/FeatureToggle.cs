using System.Reflection;

namespace ScoreTracker.Domain.Models;

public enum FeatureToggle
{
    [FeatureToggleInfo("Phoenix 2 seasons")]
    Seasons,

    [FeatureToggleInfo("PIU Scores Leaderboards")]
    Leaderboards,

    [FeatureToggleInfo("Component library")]
    ComponentLibrary,

    [FeatureToggleInfo("2026 recap")]
    Recap2026,

    [FeatureToggleInfo("New Account page")]
    AccountPage,

    [FeatureToggleInfo("Community Tools pages")]
    CommunityToolsPages,

    [FeatureToggleInfo("Community map")]
    CommunityMap,

    [FeatureToggleInfo("Weekly Charts, one open board")]
    OpenBoard,

    [FeatureToggleInfo("Sessions as a skyline")]
    Skyline,

    [FeatureToggleInfo("New Chart Randomizer")]
    Randomizer,

    [FeatureToggleInfo("New Chart Details")]
    ChartDetails,

    [FeatureToggleInfo("Charts on every mix")]
    EveryMix
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class FeatureToggleInfoAttribute(string title) : Attribute
{
    public string Title { get; } = title;
}

public static class FeatureToggleHelpers
{
    public static FeatureToggleInfoAttribute Info(this FeatureToggle toggle)
    {
        return typeof(FeatureToggle).GetField(toggle.ToString())?.GetCustomAttribute<FeatureToggleInfoAttribute>()
               ?? throw new InvalidOperationException($"{toggle} has no {nameof(FeatureToggleInfoAttribute)}.");
    }
}
