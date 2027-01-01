using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetSongAddressesHandler(IChartRepository charts) : IRequestHandler<GetSongAddressesQuery, IReadOnlyList<string>>
{
    public async Task<IReadOnlyList<string>> Handle(GetSongAddressesQuery request, CancellationToken cancellationToken)
    {
        return (await charts.GetCatalog(cancellationToken)).Songs.Where(song => song.WithoutGhosts() != null)
            .Select(song => song.Song.PagePath()).Order(StringComparer.Ordinal).ToArray();
    }
}
