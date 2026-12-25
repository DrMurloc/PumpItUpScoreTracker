using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services.HomeDashboard;

namespace ScoreTracker.Web.Components.HomeWidgets;

public static class FolderLevelsDefaults
{
    public static int CapacityFor(SizePreset size) => size.Token switch
    {
        "1x1" => 1,
        "2x1" => 2,
        "2x2" => 4,
        "2x3" => 7,
        _ => 4
    };

    public static List<FolderLevelsTarget> Suggest(int capacity, double singlesCompetitive,
        double doublesCompetitive)
    {
        var singles = Walk(ChartTypeCategory.Single, singlesCompetitive).GetEnumerator();
        var doubles = Walk(ChartTypeCategory.Double, doublesCompetitive).GetEnumerator();

        var picks = new List<FolderLevelsTarget>();
        var takeSingles = true;
        while (picks.Count < capacity)
        {
            var source = takeSingles ? singles : doubles;
            var other = takeSingles ? doubles : singles;
            if (!source.MoveNext())
            {
                if (!other.MoveNext()) break;
                picks.Add(other.Current);
            }
            else
            {
                picks.Add(source.Current);
            }

            takeSingles = !takeSingles;
        }

        return picks;
    }

    private static IEnumerable<FolderLevelsTarget> Walk(ChartTypeCategory category, double competitive)
    {
        var (min, max) = FolderLevels.Range(category);
        var centre = Math.Clamp((int)Math.Floor(competitive), min, max);
        yield return new FolderLevelsTarget { Type = category, Level = centre };

        for (var offset = 1; offset <= max - min; offset++)
        {
            if (centre + offset <= max) yield return new FolderLevelsTarget { Type = category, Level = centre + offset };
            if (centre - offset >= min) yield return new FolderLevelsTarget { Type = category, Level = centre - offset };
        }
    }
}
