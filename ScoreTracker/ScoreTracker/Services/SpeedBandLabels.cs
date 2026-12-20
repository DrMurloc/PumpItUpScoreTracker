using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

public static class SpeedBandLabels
{
    public const string ListName = "Speed";

    public static int IndexOf(TierListCategory band)
    {
        return band switch
        {
            TierListCategory.Overrated => 0,
            TierListCategory.VeryEasy => 1,
            TierListCategory.Medium => 2,
            TierListCategory.Hard => 3,
            _ => 4
        };
    }

    public static string KeyOf(TierListCategory band)
    {
        return band switch
        {
            TierListCategory.Overrated => "Very Slow",
            TierListCategory.VeryEasy => "Slow",
            TierListCategory.Medium => "Mid Tempo",
            TierListCategory.Hard => "Fast",
            _ => "Very Fast"
        };
    }

    public static bool IsClaim(TierListCategory band)
    {
        return IndexOf(band) is 0 or 4;
    }
}
