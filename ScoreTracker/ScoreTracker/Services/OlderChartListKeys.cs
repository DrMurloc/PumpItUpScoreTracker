using System.Globalization;
using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

internal sealed class OlderChartListKeys(ChartListKeys keys)
{
    private const int LowestLevel = 1;
    private const int HighestLevel = 29;
    private const int FewestPlayers = 2;
    private const int MostPlayers = 5;
    private const int LongestSong = 999 * 60 + 59;
    private const string CoOps = "CoOp";

    private static readonly string[] Names =
    [
        "Song", "SongName", "LevelMin", "LevelMax", "Difficulty", "Type", "ChartType", "CoOp", "Slots", "SongType",
        "Channel", "Artist", "SongArtist", "StepArtist", "BpmMin", "BpmMax", "NpsMin", "NpsMax", "NoteMin", "NoteMax",
        "DurMin", "DurMax", "Badges", "DebutMix", "Version", "Debut", "PassDiff", "ScoreDiff", "Vote", "SlMin", "SlMax",
        "State", "ScoreState", "PhxPlate", "PhxMin", "PhxMax", "PhxGrade", "LegGrade", "RecFrom", "RecTo", "Saved", "Dir"
    ];

    private static readonly IReadOnlyDictionary<ChartType, string> TypeNames = new Dictionary<ChartType, string>
    {
        [ChartType.Single] = "Single",
        [ChartType.Double] = "Double",
        [ChartType.CoOp] = "Co-op",
        [ChartType.HalfDouble] = "Half-Double",
        [ChartType.SinglePerformance] = "Single Performance",
        [ChartType.DoublePerformance] = "Double Performance"
    };

    private static readonly IReadOnlyDictionary<TierListCategory, string> Rungs = new Dictionary<TierListCategory, string>
    {
        [TierListCategory.Overrated] = "Overrated",
        [TierListCategory.VeryEasy] = "Very Easy",
        [TierListCategory.Easy] = "Easy",
        [TierListCategory.Medium] = "Medium",
        [TierListCategory.Hard] = "Hard",
        [TierListCategory.VeryHard] = "Very Hard",
        [TierListCategory.Underrated] = "Underrated"
    };

    private static readonly IReadOnlyDictionary<string, ChartScoreStateFilter> OldestStates =
        new Dictionary<string, ChartScoreStateFilter>(StringComparer.OrdinalIgnoreCase)
        {
            ["passed"] = ChartScoreStateFilter.Passed,
            ["broken"] = ChartScoreStateFilter.Failed,
            ["notpassed"] = ChartScoreStateFilter.Failed,
            ["ungraded"] = ChartScoreStateFilter.Unplayed
        };

    public bool Any => Names.Any(keys.Has) || NamesItsSortTheOlderWay;

    private bool NamesItsSortTheOlderWay =>
        keys.Pick<ChartSearchSort>("Sort") != null && ChartListSorts.Read(keys.Text("Sort")!).Sort == null;

    public async Task<string?> ToFilter(IMediator mediator, MixEnum mix, DateOnly today,
        CancellationToken cancellationToken)
    {
        if (!Names.Any(keys.Has)) return null;

        var charts = (await mediator.Send(new GetChartsQuery(mix), cancellationToken)).ToArray();
        var slots = await ThoseSomeMixHas(keys.Picks<LegacySlot>("Slots"), mix, async each =>
            (await mediator.Send(new GetChartsQuery(each), cancellationToken)).Select(chart => chart.Slot)
            .OfType<LegacySlot>());
        var versions = await ThoseSomeMixHas(keys.List("Version"), mix, async each =>
            (await mediator.Send(new GetMixVersionsQuery(each), cancellationToken)).Select(version => version.Name));
        var ofThisMix = versions.Count < 2
            ? []
            : (await mediator.Send(new GetMixVersionsQuery(mix), cancellationToken)).Select(version => version.Name).ToArray();

        var conditions = new List<string>();
        conditions.AddRange(Levels(charts, slots));
        conditions.AddRange(OneOf("songType", keys.Picks<SongType>("SongType").Select(SongTypeText.Name)));
        conditions.AddRange(OneOf("channel", keys.Picks<Channel>("Channel").Select(channel => channel.GetName())));
        conditions.AddRange(OneOf("artist", keys.List("Artist", "SongArtist")));
        conditions.AddRange(OneOf("stepArtist", keys.List("StepArtist")));
        conditions.AddRange(Between("bpm", "Bpm", decimals: 2));
        conditions.AddRange(Between("nps", "Nps", decimals: 1));
        conditions.AddRange(Between("noteCount", "Note", decimals: 0));
        conditions.AddRange(Lengths(charts));
        conditions.AddRange(OneOf("skill", BadgeLabels.KnownBadges.Intersect(keys.List("Badges"), StringComparer.OrdinalIgnoreCase)
            .Select(BadgeLabels.DisplayName)));
        conditions.AddRange(OneOf("debutMix", keys.Picks<MixEnum>("DebutMix").Select(each => each.GetShortName())));
        conditions.AddRange(Versions(versions, ofThisMix));
        if (keys.Text("Debut") == "1") conditions.Add("debut = true");
        conditions.AddRange(OneOf("passDifficulty", RungsOf("PassDiff")));
        conditions.AddRange(OneOf("scoreDifficulty", RungsOf("ScoreDiff")));
        conditions.AddRange(Between("scoringLevel", "Sl", decimals: 1));
        conditions.AddRange(States());
        conditions.AddRange(Scores(mix));
        conditions.AddRange(Days(today));
        conditions.AddRange(OneOf("savedIn", Lists()));
        return conditions.Count == 0 ? null : string.Join(" and ", conditions);
    }

    private IEnumerable<string> Levels(IReadOnlyList<Chart> charts, IReadOnlyList<LegacySlot> slots)
    {
        int? from = keys.Number("LevelMin", "Difficulty") is { } low and > LowestLevel ? low : null;
        int? to = keys.Number("LevelMax", "Difficulty") is { } high and < HighestLevel ? high : null;
        var types = keys.Picks<ChartType>("Type", "ChartType");
        var players = keys.List("CoOp").Select(count => int.TryParse(count, CultureInfo.InvariantCulture, out var number) ? number : 0)
            .Where(count => count is >= FewestPlayers and <= MostPlayers).Distinct().Order().ToArray();

        if (from > HighestLevel) return [$"level > {HighestLevel}"];
        if (to < LowestLevel) return [$"level < {LowestLevel}"];
        if (from > to) return [$"level >= {from}", $"level <= {to}"];
        if (slots.Count > 0) return [Level(slots.Select(slot => new Side(slot.ToString(), from, to))), ..Types(types), ..Players(players)];
        if (from == null && to == null && players.Length == 0) return Types(types);

        var coOpsHere = charts.Where(chart => chart.Type == ChartType.CoOp).ToArray();
        var levelsArePlayers = coOpsHere.Count(chart => chart.Level != chart.PlayerCount) * 2 <= coOpsHere.Length;
        if (players.Length > 0) return PlayersWithin(players, from, to, types, levelsArePlayers);

        var fewest = from > FewestPlayers ? from : null;
        var most = to < MostPlayers ? to : null;
        var coOps = levelsArePlayers && (fewest ?? FewestPlayers) <= (most ?? MostPlayers) ? new Side(CoOps, fewest, most) : null;
        var bySides = new Side("", from, to);
        return types switch
        {
            [ChartType.CoOp] when coOps != null => [Level([coOps])],
            [ChartType.Single] => [Level([bySides with { Letters = "S" }]), ..BringsOthers(types[0]) ? Types(types) : []],
            [ChartType.Double] => [Level([bySides with { Letters = "D" }]), ..BringsOthers(types[0]) ? Types(types) : []],
            _ => coOps != null && (types.Count == 0 || types.Contains(ChartType.CoOp)) && coOpsHere.Length > 0
                ? [Level([bySides, coOps]), ..Types(types)]
                : [Level([bySides]), ..Types(types)]
        };

        bool BringsOthers(ChartType type)
        {
            return charts.Any(chart => chart.Type != type && chart.Type.Category() == type.Category() &&
                                       chart.Level >= (from ?? LowestLevel) && chart.Level <= (to ?? HighestLevel));
        }
    }

    private static IEnumerable<string> PlayersWithin(IReadOnlyList<int> players, int? from, int? to,
        IReadOnlyList<ChartType> types, bool levelsArePlayers)
    {
        var others = types.Contains(ChartType.CoOp) ? [] : Types(types);
        if (from == null && to == null) return [..Players(players), ..others];
        var within = players.Where(count => levelsArePlayers && count >= (from ?? LowestLevel) && count <= (to ?? HighestLevel)).ToArray();
        return within.Length > 0 ? [..Players(within), ..others]
            : [..Players(players), Level([new Side("", from, to)]), ..others];
    }

    private static IEnumerable<string> Players(IReadOnlyList<int> players)
    {
        return players.Count == 0 ? [] : [Level(players.Select(count => new Side(CoOps, count, count)))];
    }

    private static IEnumerable<string> Types(IReadOnlyList<ChartType> types)
    {
        return OneOf("type", types.Select(type => TypeNames[type]));
    }

    private static string Level(IEnumerable<Side> sides)
    {
        var all = sides.ToArray();
        if (all is [{ IsWhole: false } side]) return Between("level", side.Letters + side.From, side.Letters + side.To, side.From, side.To).Single();
        return all.Length == 1 ? $"level = {all[0].Letters}" : $"level in ({string.Join(", ", all.Select(each => each.InAList))})";
    }

    private IEnumerable<string> Lengths(IReadOnlyList<Chart> charts)
    {
        var from = keys.Number("DurMin") is { } shortest and > 0 ? Math.Min(shortest, LongestSong) : (int?)null;
        var to = keys.Number("DurMax") is { } longest ? Math.Min(longest, LongestSong) : (int?)null;
        if (to < 0) return ["duration < 0:00"];
        if (from == null && to != null && charts.Any(chart => chart.Song.Duration == TimeSpan.Zero))
            return [$"duration in (0:00-{Clock(to)}, none)"];
        return Between("duration", Clock(from), Clock(to), from, to);
    }

    private static string Clock(int? seconds)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");
    }

    private static IEnumerable<string> Versions(IReadOnlyList<string> picked, IReadOnlyList<string> ofThisMix)
    {
        return picked.Count > 1 && ofThisMix.Take(picked.Count).ToHashSet(StringComparer.Ordinal).SetEquals(picked)
            ? [$"version <= {Quoted(ofThisMix[picked.Count - 1])}"]
            : OneOf("version", picked);
    }

    private IEnumerable<string> RungsOf(string key)
    {
        return keys.Picks<TierListCategory>(key).Where(Rungs.ContainsKey).Select(rung => Rungs[rung]);
    }

    private IEnumerable<string> States()
    {
        var picked = keys.Picks<ChartScoreStateFilter>("State");
        if (picked.Count == 0 && OldestStates.TryGetValue(keys.Text("ScoreState") ?? "", out var oldest)) picked = [oldest];
        var played = picked.Contains(ChartScoreStateFilter.Played);
        var states = (Unplayed: picked.Contains(ChartScoreStateFilter.Unplayed),
            Passed: played || picked.Contains(ChartScoreStateFilter.Passed),
            Failed: played || picked.Contains(ChartScoreStateFilter.Failed));
        return states switch
        {
            (true, false, false) => ["played = false"],
            (false, true, true) => ["played = true"],
            (false, true, false) => ["passed = true"],
            (false, false, true) => ["played = true", "passed = false"],
            (true, false, true) => ["passed = false"],
            (true, true, false) => ["(played = false or passed = true)"],
            _ => []
        };
    }

    private IEnumerable<string> Scores(MixEnum mix)
    {
        var letter = keys.Pick<XXLetterGrade>("LegGrade") is { } lowest ? $"grade >= {Quoted(lowest.ToString())}" : null;
        string[] ofPhoenix =
        [
            ..OneOf("plate", keys.Picks<PhoenixPlate>("PhxPlate").Select(plate => plate.GetShorthand())),
            ..Between("score", "Phx", decimals: 0),
            ..keys.Pick<PhoenixLetterGrade>("PhxGrade") is { } grade ? new[] { $"grade >= {Quoted(grade.GetName())}" } : []
        ];
        if (letter == null) return ofPhoenix;
        return ofPhoenix.Length == 0 || mix.UsesLegacyScoring() ? [letter] : ofPhoenix;
    }

    private IEnumerable<string> Days(DateOnly today)
    {
        var most = today.DayNumber - keys.Day("RecFrom")?.DayNumber;
        var fewest = today.DayNumber - keys.Day("RecTo")?.DayNumber;
        if (most < 0) return ["recordedDays < 0"];
        if (fewest < 0) fewest = 0;
        if (most != null && fewest == 0) fewest = null;
        return Between("recordedDays", $"{fewest}", $"{most}", fewest, most);
    }

    private IEnumerable<string> Lists()
    {
        var saved = keys.List("Saved");
        if (saved.Contains("ToDo", StringComparer.OrdinalIgnoreCase)) yield return "To Do";
        if (saved.Contains("Favorites", StringComparer.OrdinalIgnoreCase)) yield return "Favorites";
    }

    private IEnumerable<string> Between(string field, string key, int decimals)
    {
        var step = (decimal)Math.Pow(10, decimals);
        var from = Near(keys.Decimal($"{key}Min"), value => Math.Ceiling(value * step) / step);
        var to = Near(keys.Decimal($"{key}Max"), value => Math.Floor(value * step) / step);
        return Between(field, Written(from), Written(to), from, to);
    }

    private static decimal? Near(decimal? value, Func<decimal, decimal> round)
    {
        return value is { } known ? round(Math.Clamp(known, -1_000_000_000, 1_000_000_000)) : null;
    }

    private static string Written(decimal? number)
    {
        return number?.ToString("0.##", CultureInfo.InvariantCulture) ?? "";
    }

    private static IEnumerable<string> Between(string field, string from, string to, decimal? low, decimal? high)
    {
        if (low != null && low == high) return [$"{field} = {from}"];
        if (low >= 0 && low < high) return [$"{field} between {from}-{to}"];
        return [..low == null ? [] : new[] { $"{field} >= {from}" }, ..high == null ? [] : new[] { $"{field} <= {to}" }];
    }

    private static IEnumerable<string> OneOf(string field, IEnumerable<string> names)
    {
        var quoted = names.Select(Quoted).ToArray();
        return quoted.Length switch
        {
            0 => [],
            1 => [$"{field} = {quoted[0]}"],
            _ => [$"{field} in ({string.Join(", ", quoted)})"]
        };
    }

    private static string Quoted(string name)
    {
        return $"'{name.Replace("'", "''")}'";
    }

    private static async Task<IReadOnlyList<T>> ThoseSomeMixHas<T>(IReadOnlyList<T> picked, MixEnum inView,
        Func<MixEnum, Task<IEnumerable<T>>> on) where T : notnull
    {
        var known = new HashSet<T>();
        foreach (var mix in Enum.GetValues<MixEnum>().OrderBy(mix => mix != inView))
            if (!picked.All(known.Contains)) known.UnionWith(await on(mix));
        return picked.Where(known.Contains).ToArray();
    }

    private sealed record Side(string Letters, int? From, int? To)
    {
        public bool IsWhole => From == null && To == null;

        public string InAList
        {
            get
            {
                if (IsWhole) return Letters;
                var (from, to) = Letters == CoOps ? (From ?? FewestPlayers, To ?? MostPlayers) : (From ?? LowestLevel, To ?? HighestLevel);
                return from == to ? $"{Letters}{from}" : $"{Letters}{from}-{Letters}{to}";
            }
        }
    }
}
