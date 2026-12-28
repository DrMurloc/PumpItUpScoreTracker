using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;

namespace ScoreTracker.Catalog.Application;

internal sealed class FindChartsHandler(PqlFactReader facts) : IRequestHandler<FindChartsQuery, FoundCharts>
{
    public async Task<FoundCharts> Handle(FindChartsQuery request, CancellationToken cancellationToken)
    {
        var mix = await facts.GetMix(request.Mix, cancellationToken);
        var read = PqlReader.Read(request.Filter, mix.Words, isSignedIn: request.UserId != null);
        if (read.Mistakes.Count > 0) return FoundCharts.Refused(read.Mistakes[0]);

        var asked = PqlTree.ConditionsOf(read.Tree).Select(condition => condition.Field).ToHashSet();
        var player = request.UserId is { } userId
            ? await facts.GetPlayer(request.Mix, userId, asked, cancellationToken)
            : PqlPlayer.Nobody;
        var found = new PqlEngine(mix, player).Find(read.Tree);
        return new FoundCharts(mix.Charts.Where((_, chart) => found.Holds(chart)).Select(chart => chart.Chart).ToArray(),
            PqlLevels.NamedBy(read.Tree, mix), read.Kept, null);
    }
}
