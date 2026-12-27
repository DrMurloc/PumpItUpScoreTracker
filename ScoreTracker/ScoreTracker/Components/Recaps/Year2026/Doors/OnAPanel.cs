using System.Text.RegularExpressions;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Doors;

public static partial class OnAPanel
{
    public static Chart WithoutWhoSingsIt(Chart chart)
    {
        return chart with { Song = chart.Song with { Name = WhoSingsIt().Replace(chart.Song.Name, string.Empty) } };
    }

    [GeneratedRegex(@" \(?(?:feat|ft)\.? .*?(?=\)| - SHORT CUT| - FULL SONG|$)\)?", RegexOptions.IgnoreCase, 10_000)]
    private static partial Regex WhoSingsIt();
}
