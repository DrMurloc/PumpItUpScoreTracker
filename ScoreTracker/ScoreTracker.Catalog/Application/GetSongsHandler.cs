using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetSongsHandler : IRequestHandler<GetSongsQuery, IReadOnlyList<SongRecord>>
{
    private readonly IChartRepository _charts;

    public GetSongsHandler(IChartRepository charts)
    {
        _charts = charts;
    }

    public async Task<IReadOnlyList<SongRecord>> Handle(GetSongsQuery request, CancellationToken cancellationToken)
    {
        var charts = await _charts.GetChartsWithGhosts(request.Mix, cancellationToken: cancellationToken);
        return charts
            .GroupBy(c => c.Song.Name)
            .OrderBy(g => g.Key.ToString(), StringComparer.OrdinalIgnoreCase)
            .Select(g => SongRecord.From(g.OrderBy(c => c.IsGhost).First().Song))
            .ToArray();
    }
}
