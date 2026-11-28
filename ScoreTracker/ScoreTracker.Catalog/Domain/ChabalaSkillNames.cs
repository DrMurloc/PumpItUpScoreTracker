namespace ScoreTracker.Catalog.Domain;

internal static class ChabalaSkillNames
{
    private static readonly IReadOnlyDictionary<string, string> DisplayNames =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["VeryFast"] = "Very Fast",
            ["Fast"] = "Fast",
            ["Moderate"] = "Moderate",
            ["Slow"] = "Slow",
            ["EndRun"] = "End Run",
            ["Stamina"] = "Stamina",
            ["Twists"] = "Twists",
            ["Technical"] = "Technical",
            ["HalfDouble"] = "Half-Double",
            ["Brackets"] = "Brackets",
            ["Jumps"] = "Jumps",
            ["Bursts"] = "Bursts",
            ["Drills"] = "Drills",
            ["BracketsAndRuns"] = "Brackets & Runs",
            ["Jacks"] = "Jacks",
            ["Gimmicks"] = "Gimmicks",
            ["Runs"] = "Runs"
        };

    public static string DisplayName(string storedName)
    {
        return DisplayNames.TryGetValue(storedName, out var known) ? known : storedName;
    }
}
