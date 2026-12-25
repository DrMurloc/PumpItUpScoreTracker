using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;

namespace ScoreTracker.Web.Services;

public static class TierListText
{
    public static string Heading(IStringLocalizer localizer)
    {
        return localizer["Tier Lists"];
    }

    public static string Heading(IStringLocalizer localizer, ChartTypeCategory folder, int level, MixEnum mix)
    {
        return $"{FolderLabels.WithLevel(localizer, folder, mix, level)} {localizer["Tier List"]}";
    }

    public static string Title(string heading, MixEnum mix)
    {
        return $"{heading} — {mix.GetName()}";
    }
}
