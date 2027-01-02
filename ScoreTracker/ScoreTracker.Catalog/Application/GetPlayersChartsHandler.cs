using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetPlayersChartsHandler(PqlFactReader facts) : IRequestHandler<GetPlayersChartsQuery, PlayersCharts>
{
    public async Task<PlayersCharts> Handle(GetPlayersChartsQuery request, CancellationToken cancellationToken)
    {
        var mixes = await facts.GetMixes(request.Mixes, cancellationToken);
        var player = await facts.GetPlayersRecord(mixes.Each, request.UserId, cancellationToken);
        return player.TheirsAmong(mixes.All.Each.Select(chart => mixes.Charts[chart].Chart).ToArray());
    }
}
