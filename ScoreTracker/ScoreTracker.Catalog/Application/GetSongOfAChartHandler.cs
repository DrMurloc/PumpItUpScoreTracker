using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetSongOfAChartHandler(SongReader songs) : IRequestHandler<GetSongOfAChartQuery, SongOfAChart?>
{
    public async Task<SongOfAChart?> Handle(GetSongOfAChartQuery request, CancellationToken cancellationToken)
    {
        var (catalog, index) = await songs.Read(cancellationToken);
        return catalog.Find(request.ChartId) is { } chart && index.SongInNumbers(chart.SongId) is { } song
            ? song with { StepsCredit = index.StepsCreditOf(chart.On[0]) }
            : null;
    }
}
