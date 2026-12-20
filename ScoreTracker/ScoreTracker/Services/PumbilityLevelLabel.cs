using ScoreTracker.Domain.Models.Titles.Phoenix2;

namespace ScoreTracker.Web.Services;

public static class PumbilityLevelLabel
{
    public static string Of(Phoenix2PumbilityLevel rung, string unranked)
    {
        if (rung.Gem is not { } gem) return unranked;
        return rung.Level is { } level ? $"{gem} LV.{level}" : gem.ToString();
    }
}
