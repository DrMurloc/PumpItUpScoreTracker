using System.Globalization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Application;

internal sealed class ChartListSorter(IChartRepository charts, ChartFactReader facts, ChartNameReader names)
{
    private const double MoreThanAnyScore = 1_000_000_000;
    private const double MoreThanAnyLevel = 100_000;
    private const double MoreThanAnyMixes = 10_000_000;

    public async Task<IEnumerable<int>> Sort(IReadOnlyList<int> found, PqlMixes mixes, GetChartListQuery asked,
        PlayerBests bests, CancellationToken cancellationToken)
    {
        var places = await names.GetPlaces(CultureInfo.CurrentCulture, cancellationToken);
        var sort = asked.Sort ?? ChartSearchSort.Level;
        Func<int, double> key = sort switch
        {
            ChartSearchSort.ScoringLevel => By(chart => chart.ScoringLevel),
            ChartSearchSort.PassDifficulty => By(chart => chart.PassDifficulty is { } rung and not TierListCategory.Unrecorded ? (int)rung : null),
            ChartSearchSort.Popularity => By(await Players(mixes.Each, cancellationToken)),
            ChartSearchSort.DebutEra => By(await Days(cancellationToken)),
            ChartSearchSort.Name => By(PlaceOf),
            ChartSearchSort.Bpm => mixes.Column(PqlFields.Bpm).High,
            ChartSearchSort.Nps => mixes.Column(PqlFields.Nps).High,
            ChartSearchSort.Duration => mixes.Column(PqlFields.Duration).High,
            ChartSearchSort.YoursFirst when asked.UserId != null => YoursFirst,
            ChartSearchSort.MyGrade when asked.UserId != null => By(chart => bests.Of(chart.Chart) is { } best ? GradeOf(best) : null),
            ChartSearchSort.MyRecent when asked.UserId != null => By(chart => bests.Of(chart.Chart)?.RecordedOn.UtcTicks),
            _ => mixes.HardnessOf
        };
        var turn = asked.IsTurnedRound == (sort == ChartSearchSort.Name) ? -1 : 1;
        return found.Select(chart => (Place: chart, mixes.Charts[chart].Chart, Key: key(chart) * turn))
            .OrderBy(each => double.IsNaN(each.Key)).ThenBy(each => each.Key)
            .ThenByDescending(each => sort == ChartSearchSort.YoursFirst ? mixes.HardnessOf(each.Place) : 0).ThenBy(each => places[each.Chart.Song.Name])
            .ThenBy(each => each.Chart.Type.Category()).ThenBy(each => each.Chart.Type).ThenBy(each => (int)each.Chart.Level)
            .Select(each => each.Place);

        double YoursFirst(int chart)
        {
            var id = mixes.Charts[chart].Chart.Id;
            var playedHere = mixes.Each.Count(mix => bests.Has(id, mix));
            return playedHere == 0
                ? double.NaN
                : playedHere * MoreThanAnyMixes + bests.ByMix.Keys.Count(mix => bests.Has(id, mix)) * MoreThanAnyLevel + mixes.HardnessOf(chart);
        }

        double? PlaceOf(PqlChart chart)
        {
            return places[chart.Chart.Song.Name];
        }

        Func<int, double> By(Func<PqlChart, double?> fact)
        {
            return chart => fact(mixes.Charts[chart]) ?? double.NaN;
        }
    }

    private async Task<Func<PqlChart, double?>> Players(IEnumerable<MixEnum> mixes, CancellationToken cancellationToken)
    {
        var counts = new Dictionary<MixEnum, IReadOnlyDictionary<Guid, ChartScoreAggregate>>();
        foreach (var mix in mixes) counts[mix] = await facts.GetEveryScoreCount(mix, cancellationToken);
        return chart => counts[chart.Chart.Mix].GetValueOrDefault(chart.Chart.Id)?.Count ?? 0;
    }

    private async Task<Func<PqlChart, double?>> Days(CancellationToken cancellationToken)
    {
        var catalog = await charts.GetCatalog(cancellationToken);
        var began = Enum.GetValues<MixEnum>()
            .ToDictionary(mix => mix, mix => catalog.VersionsOf(mix).Min(version => version.ReleaseDate));
        return chart => (chart.Chart.Debut?.ReleaseDate ?? began[chart.Chart.OriginalMix])?.DayNumber;
    }

    private static double? GradeOf(PlayerBest best)
    {
        return best.LegacyGrade is { } letter
            ? (int)letter * MoreThanAnyScore + Math.Min(best.LegacyScore ?? 0, MoreThanAnyScore - 1)
            : best.PhoenixScore;
    }
}
