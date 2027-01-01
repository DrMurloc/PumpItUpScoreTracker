using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetChartListHandler(PqlFactReader filters, ChartFactReader facts, ChartNameReader names,
    ChartListSorter sorter) : IRequestHandler<GetChartListQuery, ChartListPage>
{
    public async Task<ChartListPage> Handle(GetChartListQuery request, CancellationToken cancellationToken)
    {
        var mixes = await filters.GetMixes(request.Mixes, cancellationToken);
        var typed = await names.Find(request.Text, mixes, cancellationToken);
        var bests = request.UserId is { } userId
            ? new PlayerBests(await facts.GetBests(request.Sort == ChartSearchSort.YoursFirst ? Enum.GetValues<MixEnum>() : mixes.Each,
                userId, cancellationToken))
            : PlayerBests.OfNobody;
        var filter = request.Filter ?? "";
        var context = new PqlContext(mixes, await Player(request, mixes, cancellationToken),
            new GetPqlHelpQuery(request.Mixes, request.UserId, filter) { OffersEveryMix = true }, cancellationToken);
        var search = new ChartListSearch(context, filter, typed.Charts);

        var found = Enumerable.Range(0, mixes.Charts.Count).Where(search.Found.Holds).ToArray();
        var lastPage = Math.Max(1, (found.Length + request.PageSize - 1) / request.PageSize);
        var number = Math.Clamp(request.Page ?? 1, 1, lastPage);
        var sorted = (await sorter.Sort(found, mixes, request, bests, cancellationToken))
            .Select(chart => mixes.Charts[chart].Chart);
        var isAFile = request.Page == null;
        var shown = isAFile ? sorted : sorted.Skip((number - 1) * request.PageSize).Take(request.PageSize);
        var withCounts = isAFile ? request.IncludeScoreCounts : request.Sort == ChartSearchSort.Popularity;

        var page = new ChartListPage(
            await Results(shown.ToArray(), withCounts, areKept: isAFile, bests, cancellationToken), found.Length, number)
        {
            Filter = filter, WrittenFilter = search.Written, IsWhole = search.IsWhole, LeftOut = search.LeftOut,
            Meant = typed.Meant
        };
        return isAFile
            ? page
            : page with
            {
                Conditions = search.Conditions, CountWithoutText = search.CountWithoutText,
                QuickFilters = search.QuickFilters, Ids = found.Select(chart => mixes.Charts[chart].Chart.Id).ToArray(),
                KnownFields = mixes.Fields.Select(field => field.Name).ToArray()
            };
    }

    private async Task<PqlPlayer> Player(GetChartListQuery request, PqlMixes mixes, CancellationToken cancellationToken)
    {
        if (request.UserId is not { } userId) return PqlPlayer.Nobody;
        var asked = PqlQuestion.Of(new FindChartsQuery(request.Mixes, request.Filter ?? "", userId), mixes).Fields;
        return await filters.GetPlayer(mixes, userId, [PqlFields.Passed, ..asked], cancellationToken);
    }

    private async Task<IReadOnlyList<ChartSearchResult>> Results(IReadOnlyList<Chart> charts, bool withCounts, bool areKept,
        PlayerBests bests, CancellationToken cancellationToken)
    {
        var steps = await facts.GetSteps(cancellationToken);
        var results = new Dictionary<Chart, ChartSearchResult>(ReferenceEqualityComparer.Instance);
        foreach (var onMix in charts.GroupBy(chart => chart.Mix))
        {
            var community = await facts.GetCommunity(onMix.Key, cancellationToken);
            var counts = !withCounts ? new Dictionary<Guid, ChartScoreAggregate>()
                : areKept || onMix.Key.UsesLegacyScoring() ? await facts.GetEveryScoreCount(onMix.Key, cancellationToken)
                : await facts.CountScores(onMix.Key, onMix.Select(chart => chart.Id).ToArray(), cancellationToken);
            foreach (var chart in onMix)
                results[chart] = ChartResults.Of(chart, steps(chart.Id), community, bests.Of(chart),
                    counts.GetValueOrDefault(chart.Id));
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
}
