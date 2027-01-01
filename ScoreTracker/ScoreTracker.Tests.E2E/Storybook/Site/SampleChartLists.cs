using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.E2E.Storybook.Search;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

internal static class SampleChartLists
{
    private const string OnlyPassed = "passed = true";
    private const string OnlyNotPassed = "passed = false";

    private static readonly ChartBadge[] Skills = new[] { "Brackets", "Bracket Twists", "Hold Footslides", "Cross-pad Transitions", "Yog Walks" }.Select(name => new ChartBadge(name, name, BadgeCategory.Brackets)).ToArray();

    private static readonly ChartSearchResult[] All = PhoenixTwoSongs.ChartsOn(MixEnum.Phoenix2).OrderByDescending(chart => (int)chart.Level).ThenBy(chart => chart.Song.Name.ToString(), StringComparer.Ordinal).Select(Found).ToArray();

    public static PlayersCharts YourCharts { get; } = new(new HashSet<Guid>(), new HashSet<Guid>(), Passed(), new HashSet<Guid>(), Passed());

    public static ChartListPage Answer(GetChartListQuery asked)
    {
        var named = All.Where(found => found.Chart.Song.Name.ToString().Contains(asked.Text ?? "", StringComparison.OrdinalIgnoreCase)).ToArray();
        var fits = named.Where(found => asked.Filter switch { OnlyPassed => found.My != null, OnlyNotPassed => found.My == null, _ => true }).ToArray();
        if (asked.Sort == ChartSearchSort.Name) fits = fits.OrderBy(found => found.Chart.Song.Name.ToString(), StringComparer.Ordinal).ToArray();
        var (size, page) = (asked.PageSize, Math.Clamp(asked.Page ?? 1, 1, Math.Max(1, (fits.Length + asked.PageSize - 1) / asked.PageSize)));
        return new ChartListPage(fits.Skip((page - 1) * size).Take(size).ToArray(), fits.Length, page)
        {
            Filter = asked.Filter ?? "", WrittenFilter = asked.Filter ?? "", Ids = fits.Select(found => found.Chart.Id).ToArray(),
            KnownFields = ["stepArtist", "skill", "passDifficulty", "scoringLevel", "nps", "bpm"],
            QuickFilters = [Quick(QuickFilterKind.NotPassed, OnlyNotPassed, found => found.My == null), Quick(QuickFilterKind.Passed, OnlyPassed, found => found.My != null)]
        };

        ChartListQuickFilter Quick(QuickFilterKind kind, string filter, Func<ChartSearchResult, bool> fitsIt) => new(kind, asked.Filter == filter ? "" : filter, asked.Filter == filter, named.Count(fitsIt), []);
    }

    private static HashSet<Guid> Passed() => All.Where(found => found.My != null).Select(found => found.Chart.Id).ToHashSet();

    private static ChartSearchResult Found(Chart chart, int at)
    {
        var made = chart with { StepArtist = "EXC", Song = chart.Song with { Bpm = Bpm.From(180, 180) } };
        return new ChartSearchResult(made, chart.Mix, Skills, 7.3m, TierListCategory.Hard, null, null, 21.4, null, 40, 2,
            at % 3 == 0 ? new ChartSearchMyState(971_204, PhoenixLetterGrade.SPlus, PhoenixPlate.SuperbGame, null, null, false, true, new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)) : null);
    }
}
