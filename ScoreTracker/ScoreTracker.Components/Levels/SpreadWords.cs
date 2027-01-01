using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal static class SpreadWords
{
    public static string Of(Folder folder, int charts, IStringLocalizer l) => (folder.Type == ChartType.Single, charts == 1) switch
    {
        (true, true) => l["Single {0}: {1} chart", folder.Level!, charts],
        (true, false) => l["Single {0}: {1} charts", folder.Level!, charts.ToString("N0")],
        (false, true) => l["Double {0}: {1} chart", folder.Level!, charts],
        _ => l["Double {0}: {1} charts", folder.Level!, charts.ToString("N0")]
    };

    public static string InShort(Folder folder, int charts, IStringLocalizer l) => folder.Type == ChartType.Single
        ? l["Single {0}: {1}", folder.Level!, charts.ToString("N0")]
        : l["Double {0}: {1}", folder.Level!, charts.ToString("N0")];
}
