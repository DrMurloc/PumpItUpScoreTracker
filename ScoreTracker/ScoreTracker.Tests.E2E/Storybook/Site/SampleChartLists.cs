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

    private static readonly ChartSearchResult[] All = FilteredSongs.ChartsOn(MixEnum.Phoenix2).OrderByDescending(chart => (int)chart.Level).ThenBy(chart => chart.Song.Name.ToString(), StringComparer.Ordinal).Select(Found).ToArray();

    public static PlayersCharts YourCharts { get; } = new(new HashSet<Guid>(), new HashSet<Guid>(), Passed(), new HashSet<Guid>(), Passed());

    public static ChartListPage Answer(GetChartListQuery asked)
    {
        var (answer, found) = FilteredSongs.Answer(asked);
        var fits = All.Where(each => found.Contains(each.Chart.Id)).ToArray();
        if (asked.Sort == ChartSearchSort.Name) fits = fits.OrderBy(each => each.Chart.Song.Name.ToString(), StringComparer.Ordinal).ToArray();
        var (size, page) = (asked.PageSize, Math.Clamp(asked.Page ?? 1, 1, Math.Max(1, (fits.Length + asked.PageSize - 1) / asked.PageSize)));
        return answer with { Charts = fits.Skip((page - 1) * size).Take(size).ToArray(), Number = page, Ids = fits.Select(each => each.Chart.Id).ToArray() };
    }

    private static HashSet<Guid> Passed() => All.Where(found => found.My != null).Select(found => found.Chart.Id).ToHashSet();

    private static ChartSearchResult Found(Chart chart)
    {
        var made = chart with { StepArtist = "EXC", Song = chart.Song with { Bpm = Bpm.From(180, 180) } };
        return new ChartSearchResult(made, chart.Mix, Skills, 7.3m, TierListCategory.Hard, null, null, 21.4, null, 40, 2,
            FilteredSongs.IsPassed(chart) ? new ChartSearchMyState(971_204, PhoenixLetterGrade.SPlus, PhoenixPlate.SuperbGame, null, null, false, true, new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)) : null);
    }
}
