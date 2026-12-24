using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal static class CopyMark
{
    public static readonly MarkupString Pictures = new(IconArt.Draw(IconName.Copy).Value + IconArt.Draw(IconName.Done, mark: "data-tick").Value);
}
