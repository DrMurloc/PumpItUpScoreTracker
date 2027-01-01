using System.Globalization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class ChartListSorter(IChartRepository charts, ChartFactReader facts, ChartNameReader names)
{
    private const double MoreThanAnyScore = 1_000_000_000;
    private const double MoreThanAnyGrade = 100_000_000_000;
    private const double MoreThanAnyLevel = 100_000;
    private const double MoreThanAnyMixes = 10_000_000;

    public async Task<IEnumerable<int>> Sort(IReadOnlyList<int> found, PqlMixes mixes, GetChartListQuery asked,
        PlayerBests bests, CancellationToken cancellationToken)
    {
        var places = await names.GetPlaces(CultureInfo.CurrentCulture, cancellationToken);
        var sort = asked.Sort ?? ChartSearchSort.Level;
        var played = bests.ByMix.Where(mix => mix.Value.Count > 0).Select(mix => mix.Key).ToArray();
        Func<int, double> key = sort switch
        {
            ChartSearchSort.ScoringLevel => By(chart => chart.ScoringLevel),
            ChartSearchSort.PassDifficulty => By(chart => chart.PassDifficulty is { } rung and not TierListCategory.Unrecorded ? (int)rung : null),
            ChartSearchSort.Popularity => By(await Players(found.Select(chart => mixes.Charts[chart].Chart.Mix).Distinct(), cancellationToken)),
            ChartSearchSort.DebutEra => By(await Days(cancellationToken)),
            ChartSearchSort.Name => By(PlaceOf),
            ChartSearchSort.Bpm => mixes.Column(PqlFields.Bpm).High,
            ChartSearchSort.Nps => mixes.Column(PqlFields.Nps).High,
            ChartSearchSort.Duration => mixes.Column(PqlFields.Duration).High,
            ChartSearchSort.YoursFirst when asked.UserId != null => YoursFirst,
            ChartSearchSort.MyGrade when asked.UserId != null => By(mixes.AreSeveral ? NewestGrade : chart => GradeOf(bests.Of(chart.Chart))),
            ChartSearchSort.MyRecent when asked.UserId != null => By(chart => bests.Of(chart.Chart)?.RecordedOn.UtcTicks),
            ChartSearchSort.MixesItStoodOn when mixes.AreSeveral => By(chart => chart.Life.Count),
            ChartSearchSort.LevelChanges when mixes.AreSeveral => By(LevelChanges),
            _ => chart => mixes.IsBeforeExceed(chart) ? double.NaN : mixes.HardnessOf(chart)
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
            var on = played.Where(mix => bests.Has(id, mix)).ToArray();
            var playedHere = on.Count(mixes.Each.Contains);
            return playedHere == 0
                ? double.NaN
                : playedHere * MoreThanAnyMixes + on.Length * MoreThanAnyLevel + mixes.HardnessOf(chart);
        }

        double? NewestGrade(PqlChart chart)
        {
            return chart.Life.LastOrDefault(on => bests.Of(on) != null) is { } newest
                ? newest.Mix.DisplayOrder() * MoreThanAnyGrade + GradeOf(bests.Of(newest))
                : null;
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

    private static double? LevelChanges(PqlChart chart)
    {
        var levels = chart.Life.Where(on => !on.Mix.IsBesideTheMainLine() && !on.Mix.HasTheOldScale())
            .Select(on => (int)on.Level).ToArray();
        return levels.Length == 0 ? null : levels.Skip(1).Where((level, before) => level != levels[before]).Count();
    }

    private static double? GradeOf(PlayerBest? best)
    {
        return best?.LegacyGrade is { } letter
            ? (int)letter * MoreThanAnyScore + Math.Min(best.LegacyScore ?? 0, MoreThanAnyScore - 1)
            : best?.PhoenixScore;
    }
}
