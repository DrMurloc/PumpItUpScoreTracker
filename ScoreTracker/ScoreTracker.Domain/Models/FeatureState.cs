namespace ScoreTracker.Domain.Models;

public enum FeatureState
{
    Dark,
    SemiDark,
    Live
}

public static class FeatureStateRule
{
    public static string InWords(this FeatureState state) => state == FeatureState.SemiDark ? "Semi-Dark" : state.ToString();

    public static bool IsOnFor(this FeatureState state, User? person)
    {
        return state switch
        {
            FeatureState.Live => true,
            FeatureState.SemiDark => person is { IsAdmin: true },
            _ => false
        };
    }
}
