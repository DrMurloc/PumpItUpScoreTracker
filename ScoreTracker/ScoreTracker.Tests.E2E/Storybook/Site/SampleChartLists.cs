using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.E2E.Storybook.Search;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

internal static class SampleChartLists
{
    private static readonly ChartBadge[] Skills = new[] { "Brackets", "Bracket Twists", "Hold Footslides", "Cross-pad Transitions", "Yog Walks" }.Select(name => new ChartBadge(name, name, BadgeCategory.Brackets)).ToArray();

    public static PlayersCharts Answer(GetPlayersChartsQuery asked)
    {
        var on = ResultsOn(asked.Mixes);
        return new PlayersCharts(new HashSet<Guid>(), new HashSet<Guid>(), Those(result => result.My is { Passed: true }), Those(result => result.My is { Passed: true } || result.Life.Any(each => each.My is { Passed: true })), Those(result => result.My != null));

        HashSet<Guid> Those(Func<ChartSearchResult, bool> are) => on.Where(are).Select(result => result.Chart.Id).ToHashSet();
    }

    public static ChartListPage Answer(GetChartListQuery asked)
    {
        var (answer, found) = FilteredSongs.Answer(asked);
        var fits = ResultsOn(asked.Mixes).Where(each => found.Contains(each.Chart.Id)).ToArray();
        if (asked.Sort == ChartSearchSort.MixesItStoodOn) fits = fits.OrderByDescending(each => each.Life.Count).ToArray();
        if (asked.Sort == ChartSearchSort.Name) fits = fits.OrderBy(each => each.Chart.Song.Name.ToString(), StringComparer.Ordinal).ToArray();
        var (size, page) = (asked.PageSize, Math.Clamp(asked.Page ?? 1, 1, Math.Max(1, (fits.Length + asked.PageSize - 1) / asked.PageSize)));
        return answer with { Charts = fits.Skip((page - 1) * size).Take(size).ToArray(), Number = page, Ids = fits.Select(each => each.Chart.Id).ToArray() };
    }

    private static ChartSearchResult[] ResultsOn(IReadOnlyCollection<MixEnum> mixes) => FilteredSongs.ReadOn(mixes).OrderByDescending(each => (int)each.Chart.Level).ThenBy(each => each.Chart.Song.Name.ToString(), StringComparer.Ordinal)
        .Select(each => mixes.Count == 1 ? Found(each.Chart) : Found(each.Chart) with { Life = each.Life.Select(on => new ChartOnAMix(on.Mix, on.Level, on.Slot, BestOn(on))).ToArray() }).ToArray();

    private static ChartSearchMyState? BestOn(Chart chart) => FilteredSongs.BestOn(chart) is not { Passed: true } ? null
        : chart.Mix.UsesLegacyScoring() ? new ChartSearchMyState(null, null, null, XXLetterGrade.SS, null, false, true, new DateTimeOffset(2022, 12, 1, 0, 0, 0, TimeSpan.Zero))
        : new ChartSearchMyState(971_204, PhoenixLetterGrade.SPlus, PhoenixPlate.SuperbGame, null, null, false, true, new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));

    private static ChartSearchResult Found(Chart chart)
    {
        var made = chart with { StepArtist = "EXC", Song = chart.Song with { Bpm = Bpm.From(180, 180) } };
        return new ChartSearchResult(made, chart.Mix, Skills, 7.3m, TierListCategory.Hard, null, null, 21.4, null, 40, 2, BestOn(chart));
    }
}
