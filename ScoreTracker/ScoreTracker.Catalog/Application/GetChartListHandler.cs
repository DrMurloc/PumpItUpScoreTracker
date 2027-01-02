using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetChartListHandler(ListFinder finder, ChartFactReader facts, ChartListSorter sorter)
    : IRequestHandler<GetChartListQuery, ChartListPage>
{
    public async Task<ChartListPage> Handle(GetChartListQuery request, CancellationToken cancellationToken)
    {
        var found = await finder.Find(request, Listed.Charts, cancellationToken);
        var (mixes, charts) = (found.Mixes, found.Charts);
        var bests = request.UserId is { } userId
            ? new PlayerBests(await facts.GetBests(
                mixes.AreSeveral || request.Sort == ChartSearchSort.YoursFirst ? Enum.GetValues<MixEnum>() : mixes.Each,
                userId, cancellationToken))
            : PlayerBests.OfNobody;

        var number = FoundForAList.PageOf(request, charts.Length);
        var sorted = (await sorter.Sort(charts, mixes, request, bests, cancellationToken)).Select(chart => mixes.Charts[chart]);
        var shown = found.IsAFile ? sorted : sorted.Skip((number - 1) * request.PageSize).Take(request.PageSize);
        var withCounts = found.IsAFile ? request.IncludeScoreCounts : request.Sort == ChartSearchSort.Popularity;

        return found.SaidOn(new ChartListPage(
            await Results(shown.ToArray(), withCounts, found.IsAFile, mixes.AreSeveral, bests, cancellationToken), charts.Length, number)
        {
            QuickFilters = found.IsAFile ? [] : found.Search.QuickFilters,
            Ids = charts.Select(chart => mixes.Charts[chart].Chart.Id).ToArray(),
            KnownFields = mixes.Fields.Select(field => field.Name).ToArray(),
            CountBeforeExceed = CountBeforeExceed(charts, request.Sort, mixes)
        });
    }

    private static int CountBeforeExceed(IReadOnlyCollection<int> found, ChartSearchSort? sort, PqlMixes mixes)
    {
        var before = (sort ?? ChartSearchSort.Level) == ChartSearchSort.Level ? found.Count(mixes.IsBeforeExceed) : 0;
        return before == found.Count ? 0 : before;
    }

    private async Task<IReadOnlyList<ChartSearchResult>> Results(IReadOnlyList<PqlChart> charts, bool withCounts, bool isAFile,
        bool areOfSeveral, PlayerBests bests, CancellationToken cancellationToken)
    {
        var steps = await facts.GetSteps(cancellationToken);
        var results = new Dictionary<PqlChart, ChartSearchResult>(ReferenceEqualityComparer.Instance);
        foreach (var onMix in charts.GroupBy(chart => chart.Chart.Mix))
        {
            var community = await facts.GetCommunity(onMix.Key, cancellationToken);
            var counts = !withCounts ? new Dictionary<Guid, ChartScoreAggregate>()
                : isAFile ? await facts.GetEveryScoreCount(onMix.Key, cancellationToken)
                : onMix.Key.UsesLegacyScoring() ? await facts.GetEveryPlayerCount(onMix.Key, cancellationToken)
                : await facts.CountScores(onMix.Key, onMix.Select(chart => chart.Chart.Id).ToArray(), cancellationToken);
            foreach (var chart in onMix)
                results[chart] = ChartResults.Of(chart.Chart, steps(chart.Chart.Id), community, bests.Of(chart.Chart),
                    counts.GetValueOrDefault(chart.Chart.Id)) with
                {
                    Life = areOfSeveral && !isAFile ? chart.Life.Select(bests.OnAMix).ToArray() : [],
                    LevelChanges = chart.LevelChanges ?? 0
                };
        }

        return charts.Select(chart => results[chart]).ToArray();
    }
}

internal sealed record PlayerBests(IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, PlayerBest>> ByMix)
{
    public static readonly PlayerBests OfNobody = new(new Dictionary<MixEnum, IReadOnlyDictionary<Guid, PlayerBest>>());

    public bool Has(Guid chart, MixEnum mix)
    {
        return ByMix.GetValueOrDefault(mix)?.ContainsKey(chart) == true;
    }

    public PlayerBest? Of(Chart chart)
    {
        return ByMix.GetValueOrDefault(chart.Mix)?.GetValueOrDefault(chart.Id);
    }

    public ChartOnAMix OnAMix(Chart chart)
    {
        return new ChartOnAMix(chart.Mix, chart.Level, chart.Slot, ChartResults.StateOf(Of(chart)));
    }
}
