namespace ScoreTracker.Catalog.Domain.Patches;

internal static class PatchNumber
{
    public static Version? Of(string version) => Version.TryParse(version.TrimStart('v', 'V'), out var number) ? number : null;
}
