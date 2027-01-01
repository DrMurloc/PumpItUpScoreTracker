using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Tests.TestData;

internal static class Catalogs
{
    public static ChartCatalog Of(params Chart[] charts)
    {
        return Of(charts.Select(chart => chart.AddedIn).OfType<VersionStamp>().Distinct(), charts);
    }

    public static ChartCatalog Of(IEnumerable<VersionStamp> versions, params Chart[] charts)
    {
        var songs = charts.Select(chart => (chart.Song.Name, chart.Song.Artist)).Distinct().ToDictionary(song => song, _ => Guid.NewGuid());
        return new ChartCatalog(charts.GroupBy(chart => chart.Id).Select(on => new ChartLineage(songs[(on.First().Song.Name, on.First().Song.Artist)],
                on.OrderBy(chart => chart.Mix.DisplayOrder()).ToArray())).ToArray(), versions);
    }
}
