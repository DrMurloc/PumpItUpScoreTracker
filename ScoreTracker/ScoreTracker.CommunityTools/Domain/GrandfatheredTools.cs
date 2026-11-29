namespace ScoreTracker.CommunityTools.Domain;

internal static class GrandfatheredTools
{
    public static readonly Guid PiuTracker = Guid.Parse("7b1b7f8e-6f1e-4c4b-9f3e-2c0d5a9e4b10");

    private static readonly HashSet<Guid> All = new() { PiuTracker };

    public static bool Exempt(Guid toolId)
    {
        return All.Contains(toolId);
    }
}
