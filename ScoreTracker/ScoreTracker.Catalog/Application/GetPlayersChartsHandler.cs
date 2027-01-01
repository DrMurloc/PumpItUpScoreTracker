using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetPlayersChartsHandler(PqlFactReader facts) : IRequestHandler<GetPlayersChartsQuery, PlayersCharts>
{
    private static readonly PqlField[] Asked = [PqlFields.SavedIn, PqlFields.CountsIn, PqlFields.Passed, PqlFields.PassedOn];

    public async Task<PlayersCharts> Handle(GetPlayersChartsQuery request, CancellationToken cancellationToken)
    {
        var mixes = await facts.GetMixes(request.Mixes, cancellationToken);
        var player = await facts.GetPlayer(mixes, request.UserId, Asked, cancellationToken);
        var rows = mixes.Charts.Where((_, at) => mixes.All.Holds(at)).Select(chart => new PqlRow(chart, player)).ToArray();
        return new PlayersCharts(player.ToDo, Those(row => row.CountsInPumbility), Those(row => row.Pass != null),
            player.PassedOn.Keys.ToHashSet(), Those(row => row.Best != null));

        IReadOnlySet<Guid> Those(Func<PqlRow, bool> are)
        {
            return rows.Where(are).Select(row => row.Chart.Id).ToHashSet();
        }
    }
}
