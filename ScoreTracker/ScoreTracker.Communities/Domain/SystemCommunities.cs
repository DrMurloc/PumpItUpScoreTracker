using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Domain;

internal static class SystemCommunities
{
    public const string World = "World";

    public static bool IsSystem(Name communityName, bool isRegional) =>
        isRegional || string.Equals(communityName.ToString(), World, StringComparison.OrdinalIgnoreCase);
}
