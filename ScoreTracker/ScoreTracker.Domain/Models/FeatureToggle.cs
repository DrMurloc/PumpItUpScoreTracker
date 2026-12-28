using System.Reflection;

namespace ScoreTracker.Domain.Models;

public enum FeatureToggle
{
    [FeatureToggleInfo("Phoenix 2 seasons")]
    Seasons,

    [FeatureToggleInfo("PIU Scores Leaderboards", Adr = "ADR-002-piu-scores-leaderboards.md")]
    Leaderboards,

    [FeatureToggleInfo("Component library", Adr = "ADR-003-component-library.md")]
    ComponentLibrary,

    [FeatureToggleInfo("2026 recap", Adr = "ADR-004-recaps.md")]
    Recap2026,

    [FeatureToggleInfo("New Account page")]
    AccountPage,

    [FeatureToggleInfo("Community Tools pages")]
    CommunityToolsPages,

    [FeatureToggleInfo("Community map", Adr = "ADR-006-community-map.md")]
    CommunityMap,

    [FeatureToggleInfo("Weekly Charts, one open board")]
    OpenBoard,

    [FeatureToggleInfo("Sessions as a skyline")]
    Skyline,

    [FeatureToggleInfo("New Chart Randomizer", Adr = "ADR-007-pql.md")]
    Randomizer
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class FeatureToggleInfoAttribute(string title) : Attribute
{
    public string Title { get; } = title;

    public string? Adr { get; init; }
}

public static class FeatureToggleHelpers
{
    public static FeatureToggleInfoAttribute Info(this FeatureToggle toggle)
    {
        return typeof(FeatureToggle).GetField(toggle.ToString())?.GetCustomAttribute<FeatureToggleInfoAttribute>()
               ?? throw new InvalidOperationException($"{toggle} has no {nameof(FeatureToggleInfoAttribute)}.");
    }
}
