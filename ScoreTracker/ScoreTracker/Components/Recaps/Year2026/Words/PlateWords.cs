using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Words;

public static class PlateWords
{
    public static string NameOf(this IStringLocalizer<App> L, PhoenixPlate plate, MixEnum mix)
    {
        return (plate, MixProfiles.For(mix).Awards) switch
        {
            (PhoenixPlate.UltimateGame, AwardSet.RiseMarks) => L["Full Combo"],
            (PhoenixPlate.SuperbGame, AwardSet.RiseMarks) => L["No Miss"],
            (PhoenixPlate.PerfectGame, _) => L["Perfect Game"],
            (PhoenixPlate.UltimateGame, _) => L["Ultimate Game"],
            (PhoenixPlate.ExtremeGame, _) => L["Extreme Game"],
            (PhoenixPlate.SuperbGame, _) => L["Superb Game"],
            (PhoenixPlate.MarvelousGame, _) => L["Marvelous Game"],
            (PhoenixPlate.TalentedGame, _) => L["Talented Game"],
            (PhoenixPlate.FairGame, _) => L["Fair Game"],
            (PhoenixPlate.RoughGame, _) => L["Rough Game"],
            _ => throw new ArgumentOutOfRangeException(nameof(plate), plate, null)
        };
    }
}
