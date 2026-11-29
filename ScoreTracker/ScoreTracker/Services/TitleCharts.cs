using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Interface;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public static class TitleCharts
{
    public static IReadOnlyDictionary<Name, Chart> Resolve(IEnumerable<Title> titles, IEnumerable<Chart> charts)
    {
        var bySong = charts.GroupBy(c => c.Song.Name.ToString(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.OrdinalIgnoreCase);

        var resolved = new Dictionary<Name, Chart>();
        foreach (var title in titles)
        {
            if (title is not ISpecificChartTitle chartTitle) continue;
            if (!bySong.TryGetValue(chartTitle.SongName.ToString(), out var songCharts)) continue;

            var chart = songCharts.FirstOrDefault(chartTitle.AppliesToChart);
            if (chart != null) resolved[title.Name] = chart;
        }

        return resolved;
    }
}
