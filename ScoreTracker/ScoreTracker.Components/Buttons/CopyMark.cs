using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

internal static class CopyMark
{
    public static MarkupString On(IconName picture) => new(IconArt.Draw(picture).Value + IconArt.Draw(IconName.Done, mark: "data-tick").Value);

    public static string ByHand(IStringLocalizer L) =>
        string.Join('|', L["Copy it from here"].Value, L["It’s selected. Press {0}."].Value, L["It’s selected. Hold it, then pick Copy."].Value);
}
