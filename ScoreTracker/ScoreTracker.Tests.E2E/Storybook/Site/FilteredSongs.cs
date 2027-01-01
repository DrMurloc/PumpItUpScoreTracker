using System.Collections.Concurrent;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.E2E.Storybook.Search;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

internal static class FilteredSongs
{
    private static readonly string[] Versions = ["1.00.0", "1.01.0", "1.02.0", "1.03.0"];
    private static readonly string[] Skills = BadgeLabels.KnownBadges.Select(BadgeLabels.DisplayName).ToArray();
    private static readonly string[] Makers = ["EXC", "SUNNY", "CONRAD", "NIMGO", "FEFEMZ", "SPHAM", "DULKI"];
    private static readonly int[] Speeds = [110, 130, 150, 165, 180, 190, 200, 222];
    private static readonly SongType[] Lengths = [SongType.Arcade, SongType.Arcade, SongType.Arcade, SongType.ShortCut, SongType.Arcade, SongType.Remix, SongType.FullSong];
    private static readonly string[] Letters = ["A", "AA", "AAA", "S", "SS", "SSS"];
    private static readonly MixEnum[] Before = [MixEnum.Phoenix2, MixEnum.Phoenix, MixEnum.XX, MixEnum.Prime2, MixEnum.NxAbsolute];

    private static readonly ConcurrentDictionary<MixEnum, Lazy<(PqlMixes Mixes, PqlPlayer Player)>> All = new();

    public static IReadOnlyList<Chart> ChartsOn(MixEnum mix) => On(mix).Mixes.Charts.Select(facts => facts.Chart).ToArray();

    public static bool IsPassed(Chart chart) => On(chart.Mix).Player.Bests[chart.Mix].GetValueOrDefault(chart.Id)?.Passed == true;

    public static FilterAsOptions Answer(GetFilterOptionsQuery asked) => PqlOptions.Answer(Around(asked.Mixes, asked.UserId, new GetPqlHelpQuery(asked.Mixes, asked.UserId, asked.Filter) { OffersEveryMix = true }, asked.PlainSearch), asked);

    public static PqlHelp Answer(GetPqlHelpQuery asked) => new PqlHelper(Around(asked.Mixes, asked.UserId, asked, asked.PlainSearch), asked).Answer();

    public static (ChartListPage Page, IReadOnlySet<Guid> Found) Answer(GetChartListQuery asked)
    {
        var filter = asked.Filter ?? "";
        var (mixes, search) = (On(asked.Mixes.Single()).Mixes, new ChartListSearch(Around(asked.Mixes, asked.UserId, new GetPqlHelpQuery(asked.Mixes, asked.UserId, filter) { OffersEveryMix = true }, null), filter, Named(asked.Mixes.Single(), asked.Text)));
        var found = Enumerable.Range(0, mixes.Charts.Count).Where(search.Found.Holds).Select(at => mixes.Charts[at].Chart.Id).ToHashSet();
        return (new ChartListPage([], found.Count, asked.Page ?? 1)
        {
            Filter = filter, WrittenFilter = search.Written, IsWhole = search.IsWhole, LeftOut = search.LeftOut, Conditions = search.Conditions, CountWithoutText = search.CountWithoutText, QuickFilters = search.QuickFilters,
            KnownFields = mixes.Fields.Select(field => field.Name).ToArray()
        }, found);
    }

    private static PqlContext Around(IReadOnlyCollection<MixEnum> mixes, Guid? player, GetPqlHelpQuery asked, string? typed)
    {
        var made = On(mixes.Single());
        return new PqlContext(made.Mixes, player == null ? PqlPlayer.Nobody : made.Player, asked, CancellationToken.None, Named(mixes.Single(), typed));
    }

    private static (PqlMixes Mixes, PqlPlayer Player) On(MixEnum mix) => All.GetOrAdd(mix, one => new Lazy<(PqlMixes, PqlPlayer)>(() => Make(one))).Value;

    private static PqlChartSet? Named(MixEnum mix, string? typed)
    {
        var charts = On(mix).Mixes.Charts;
        return string.IsNullOrWhiteSpace(typed) ? null : PqlChartSet.Of(charts.Count, at => charts[at].Chart.Song.Name.ToString().Contains(typed, StringComparison.OrdinalIgnoreCase));
    }

    private static (PqlMixes, PqlPlayer) Make(MixEnum mix)
    {
        var charts = PhoenixTwoSongs.ChartsOn(mix).Select((chart, at) => Facts(chart, mix, at)).ToArray();
        var passed = charts.Where((_, at) => at % 3 == 0).Select((chart, at) => (chart.Chart.Id, Best: new PqlBest(true, Letters[at % Letters.Length], 900_000 + at * 7_919 % 100_000, (PhoenixPlate)(at % 8), at % 400)))
            .Concat(charts.Where((_, at) => at % 3 == 1 && at % 11 == 1).Select(chart => (chart.Chart.Id, Best: new PqlBest(false, "F", 612_345, null, 12)))).ToDictionary(each => each.Id, each => each.Best);
        var player = new PqlPlayer(new Dictionary<MixEnum, IReadOnlyDictionary<Guid, PqlBest>> { [mix] = passed },
            passed.Where(each => each.Value.Passed).ToDictionary(each => each.Key, each => (IReadOnlyList<string>)[mix.GetShortName(), .. each.Value.DaysAgo % 2 == 0 ? new[] { MixEnum.XX.GetShortName() } : []]),
            Every(charts, 9), Every(charts, 13), new Dictionary<MixEnum, IReadOnlySet<Guid>> { [mix] = Every(charts, 40) });
        var history = new PqlHistory(Enum.GetValues<MixEnum>().ToDictionary(each => each, each => (IReadOnlyList<string>)(each == mix ? Versions : [])), new Dictionary<string, int>(),
            Before.Append(mix).Select(each => each.GetShortName()).ToHashSet(), new HashSet<LegacySlot>());
        return (new PqlMixes(new PqlSheet(charts, Skills, history), [mix]), player);
    }

    private static PqlChart Facts(Chart plain, MixEnum mix, int at)
    {
        var (from, version) = (Before[at % Before.Length], Versions[at % 17 == 0 ? 1 + at % 3 : 0]);
        var length = Lengths[at % Lengths.Length];
        var chart = plain with
        {
            OriginalMix = from, StepArtist = Makers[at * 3 % Makers.Length], NoteCount = 250 + at * 37 % 1_200, AddedIn = new VersionStamp(mix, version, null, Array.IndexOf(Versions, version)),
            Song = plain.Song with { Type = length, Bpm = Bpm.From(Speeds[at % Speeds.Length], Speeds[at % Speeds.Length]), Channel = (Channel)(at % 4), Duration = TimeSpan.FromSeconds(70 + at * 13 % 120) }
        };
        return new PqlChart(chart, [.. from == mix ? Array.Empty<Chart>() : [chart with { Mix = from, AddedIn = null }], chart], [Skills[at % Skills.Length], Skills[at * 7 % Skills.Length]], 3 + at * 5 % 12,
            (TierListCategory)(at % 7), (TierListCategory)(at * 3 % 7), (int)chart.Level + at % 10 / 10.0);
    }

    private static HashSet<Guid> Every(PqlChart[] charts, int which) => charts.Where((_, at) => at % which == 0).Select(chart => chart.Chart.Id).ToHashSet();
}
