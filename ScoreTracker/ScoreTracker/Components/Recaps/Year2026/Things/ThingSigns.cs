using ScoreTracker.Web.Components.Recaps.Parts;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Things;

public static class ThingSigns
{
    public static Sign Sign(this Thing thing)
    {
        return thing switch
        {
            { Type: { } type } => SignArt.Types[type],
            { Year: { } year } => SignArt.KindsOfYear[year],
            _ => SignArt.Achievements[thing.Achievement!.Value]
        };
    }
}
