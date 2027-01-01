using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class SongReader(IChartRepository charts, CatalogMemory memory)
{
    public async Task<(ChartCatalog Catalog, SongIndex Songs)> Read(CancellationToken cancellationToken)
    {
        var catalog = await charts.GetCatalog(cancellationToken);
        return (catalog, await memory.Get(catalog, "Songs__Index", () => Task.FromResult(new SongIndex(catalog))));
    }
}
