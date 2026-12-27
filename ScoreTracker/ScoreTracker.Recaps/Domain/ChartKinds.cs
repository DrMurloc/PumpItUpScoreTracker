using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain;

internal static partial class ChartKinds
{
    private const int LongestMatchInMilliseconds = 10_000;

    public static bool IsASingleOrDouble(this Chart chart)
    {
        return chart.Type is ChartType.Single or ChartType.Double;
    }

    public static bool IsACoOpForTwo(this Chart chart)
    {
        return chart is { Type: ChartType.CoOp, PlayerCount: 2 };
    }

    public static Folder Folder(this Chart chart)
    {
        return new Folder(chart.Type, chart.Level);
    }

    public static string FullName(this Chart chart)
    {
        return $"{chart.Song.Name} {chart.DifficultyString}";
    }

    public static Name WithoutItsCut(this Song song)
    {
        return TheCut().Replace(song.Name, string.Empty);
    }

    [GeneratedRegex(@"\s*-\s*(SHORT CUT|FULL SONG)\s*-\s*$", RegexOptions.IgnoreCase, LongestMatchInMilliseconds)]
    private static partial Regex TheCut();
}
