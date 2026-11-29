namespace ScoreTracker.ExplorationTests;

internal static class ExploreOptIn
{
    public const string Variable = "PIU_EXPLORE";

    public const string Translations = "translations";
    public const string Discord = "discord";
    public const string LiveSite = "livesite";

    public static bool Names(string area)
    {
        return (Environment.GetEnvironmentVariable(Variable) ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(area, StringComparer.OrdinalIgnoreCase);
    }

    public static string SkipReason(string probe, string area)
    {
        return $"{probe}: opt in by setting the {Variable} environment variable to a comma-separated " +
               $"list that names '{area}' (e.g. {Variable}={area}), on top of its secrets.";
    }
}
