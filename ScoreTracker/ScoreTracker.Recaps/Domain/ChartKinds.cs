using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain;

internal static class ChartKinds
{
    private static readonly Regex TheCut = new(@"\s*-\s*(SHORT CUT|FULL SONG)\s*-\s*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex Spaces = new(@"\s+", RegexOptions.Compiled);

    public static bool IsASingleOrDouble(this Chart chart)
    {
        return chart.Type is ChartType.Single or ChartType.Double;
    }

    public static Name WithoutItsCut(this Song song)
    {
        return Spaces.Replace(TheCut.Replace(song.Name, string.Empty), " ");
    }
}
