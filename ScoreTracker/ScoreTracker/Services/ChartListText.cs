using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

public static class ChartListText
{
    public static string Title(IStringLocalizer localizer, MixEnum mix)
    {
        return localizer["Song List and Charts — {0}", mix.GetName()];
    }
}
