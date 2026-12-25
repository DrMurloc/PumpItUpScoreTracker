using System.Text.Json;
using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Web.Pages.Dev;

public sealed class MockedGroups(JsonElement told, Func<string, Guid> idOf)
{
    private const string Player = "0";
    private const string ACommunity = "2000000";
    private const int NobodyInTheMocks = 1_000_000;

    private static readonly IReadOnlyDictionary<string, GroupBoard2026> Called = new Dictionary<string, GroupBoard2026>
    {
        ["Best scores on the site"] = GroupBoard2026.BestScores, ["First to pass a chart"] = GroupBoard2026.FirstPasses,
        ["Names on the world's boards"] = GroupBoard2026.WorldBoards, ["Days in a row on a pad"] = GroupBoard2026.DaysInARow,
        ["Perfect Games per player"] = GroupBoard2026.PerfectGames,
        ["Passes at 24 and up per player"] = GroupBoard2026.HardPasses, ["Songs per player"] = GroupBoard2026.Songs,
        ["Days on a pad per player"] = GroupBoard2026.Days, ["Full Songs and Remixes"] = GroupBoard2026.FullSongsAndRemixes,
        ["Hardmode"] = GroupBoard2026.Hardmode, ["K-Pop"] = GroupBoard2026.KPop, ["Recap: Co-op"] = GroupBoard2026.CoOps,
        ["Charts the rest of the world skips"] = GroupBoard2026.SkippedCharts,
        ["Always a new chart"] = GroupBoard2026.NewCharts, ["Went back for revenge"] = GroupBoard2026.Revenge,
        ["Old scores beaten"] = GroupBoard2026.OldScoresBeaten, ["Title charts"] = GroupBoard2026.TitleCharts,
        ["Weekly Charts"] = GroupBoard2026.WeeklyCharts,
        ["Songs from before Fiesta"] = GroupBoard2026.SongsFromBeforeFiesta,
        ["Played together"] = GroupBoard2026.PlayedTogether,
        ["Co-ops passed together"] = GroupBoard2026.CoOpsPassedTogether
    };

    private readonly Dictionary<string, Guid> _communities = new();
    private int _nobody = NobodyInTheMocks;

    public FlagSlide? Flag()
    {
        if (MockedDeck.SlideOf(told, "flag") is not { } slide) return null;

        var country = MockedDeck.FactsOf(told, "flag")!.Value.GetProperty("country").GetString()!;
        var types = MockedDeck.FactsOf(told, "types");
        var known = types is { } counted ? counted.GetProperty("known").GetInt32() : 0;
        return new FlagSlide(country, UnderTheFlag(country, types, known), known)
        {
            WorldBoards = MockedDeck.LinesOf(slide).Where(line => MockedDeck.TextOf(line).StartsWith("{0} of the world's"))
                .Select(line => (int?)line.GetProperty("a")[0].GetProperty("v").GetInt32()).FirstOrDefault()
        };
    }

    public CommunitySlide? Community()
    {
        if (MockedDeck.SlideOf(told, "crew") is not { } slide) return null;

        var facts = MockedDeck.FactsOf(told, "crew")!.Value;
        var players = MockedDeck.LinesOf(slide).First();
        var counts = players.GetProperty("a").EnumerateArray().Where(value => value.TryGetProperty("v", out _))
            .Select(value => value.GetProperty("v").GetInt32()).ToArray();
        return new CommunitySlide(CommunityCalled(facts.GetProperty("name").GetString()!), facts.GetProperty("members")
            .EnumerateArray().Where(member => member[0].GetInt32() != 0)
            .Select(member => new Somebody(idOf(member[0].GetRawText()), TypeCalled(member[1].GetString()))).ToArray(), counts[0])
        {
            PlayersOnRise = MockedDeck.TextOf(players).Contains("this year") ? counts.ElementAtOrDefault(1) is > 0 and var onRise ? onRise : 1 : null,
            NobodyDoesItMore = facts.GetProperty("title").GetString() == "nobody"
        };
    }

    public GroupBoards<string> Flags()
    {
        return Boards("flag", "flags:", (country, _) => country!) with { EveryGroupIsTopThreeAtSomething = true };
    }

    public GroupBoards<Guid> Communities()
    {
        return Boards("crew", "communities", (name, i) => name == null ? idOf($"{ACommunity[0]}{i:000000}") : CommunityCalled(name)) with
        {
            Groups = MockedDeck.FactsOf(told, "crew") is { } facts ? facts.GetProperty("of").GetInt32() : 0
        };
    }

    public IReadOnlyDictionary<Guid, string> CommunitiesNamedTo(string viewer)
    {
        var hidden = viewer == "stranger" && MockedDeck.FactsOf(told, "crew") is { } facts && facts.GetProperty("private").GetBoolean()
            ? facts.GetProperty("name").GetString()
            : null;
        return _communities.Where(community => community.Key != hidden).ToDictionary(community => community.Value, community => community.Key);
    }

    public static PlayerType2026? TypeCalled(string? name)
    {
        return name == null ? null : MockedDeck.Named<PlayerType2026>(name);
    }

    private Somebody[] UnderTheFlag(string country, JsonElement? types, int known)
    {
        var mates = MockedDeck.FactsOf(told, "crew") is { } crew
            ? crew.GetProperty("members").EnumerateArray().Select(member => member[0].GetRawText()).ToHashSet()
            : new HashSet<string>();
        var picked = types?.GetProperty("front").EnumerateArray().Select(person => person.GetRawText()).ToList() ?? new List<string>();
        var here = told.GetProperty("people").EnumerateObject().Where(person => person.Name != Player
                && person.Value.TryGetProperty("flag", out var flag) && flag[0].GetString() == country)
            .Select(person => (Name: person.Name, Type: MockedDeck.Text(person.Value, "type"))).ToArray();
        var knownPeople = here.OrderByDescending(person => mates.Contains(person.Name)).Take(known).ToHashSet();
        var ordered = here.OrderByDescending(knownPeople.Contains).ThenByDescending(person => picked.Contains(person.Name))
            .ThenBy(person => picked.IndexOf(person.Name)).Select(person => new Somebody(idOf(person.Name), TypeCalled(person.Type))).ToList();

        var own = MockedDeck.Text(told.GetProperty("people").GetProperty(Player), "type");
        while (ordered.Count < known) ordered.Add(new Somebody(idOf($"{_nobody++}"), null));
        if (types is { } counted)
            foreach (var type in counted.GetProperty("counts").EnumerateObject())
            {
                var named = TypeCalled(type.Name);
                var missing = type.Value.GetInt32() - (type.Name == own ? 1 : 0) - ordered.Count(person => person.Type == named);
                ordered.AddRange(Enumerable.Range(0, Math.Max(0, missing)).Select(_ => new Somebody(idOf($"{_nobody++}"), named)));
            }

        var players = types is { } told2 && told2.TryGetProperty("players", out var all)
            ? all.GetInt32()
            : MockedDeck.FactsOf(told, "flag")!.Value.GetProperty("players").GetInt32();
        while (ordered.Count < players - 1) ordered.Add(new Somebody(idOf($"{_nobody++}"), null));
        return ordered.ToArray();
    }

    private GroupBoards<TGroup> Boards<TGroup>(string slide, string told2, Func<string?, int, TGroup> group) where TGroup : notnull
    {
        var boards = new Dictionary<GroupBoard2026, IReadOnlyList<Standing<TGroup>>>();
        if (MockedDeck.FactsOf(told, slide) is not { } facts || !facts.TryGetProperty("boards", out var all)) return new GroupBoards<TGroup>(0, boards);

        var unnamed = 0;
        foreach (var board in all.EnumerateArray())
        {
            var rows = board.GetProperty("top").EnumerateArray().ToList();
            if (board.TryGetProperty("mine", out var mine) && rows.All(row => row[1].GetString() != mine[1].GetString())) rows.Add(mine);
            boards[Called[board.GetProperty("board").GetString()!]] = rows.Select(row => new Standing<TGroup>(
                group(row[1].GetString(), row[1].ValueKind == JsonValueKind.Null ? ++unnamed : 0), row[0].GetInt32(),
                FigureOf(row[2].GetProperty("a")[0]))).ToArray();
        }

        var claim = MockedDeck.SlideOf(told, slide) is { } said
            ? MockedDeck.LinesOf(said).FirstOrDefault(line => MockedDeck.TextOf(line).Contains(told2) || MockedDeck.TextOf(line).StartsWith("One of"))
            : default;
        return new GroupBoards<TGroup>(claim.ValueKind == JsonValueKind.Object ? claim.GetProperty("a")[0].GetProperty("v").GetInt32() : 0, boards);
    }

    private static double FigureOf(JsonElement value)
    {
        return value.GetProperty("v").GetDouble() / (value.GetProperty("as").GetString() == "percent" ? 100 : 1);
    }

    private Guid CommunityCalled(string name)
    {
        return _communities.TryGetValue(name, out var id) ? id : _communities[name] = idOf($"{int.Parse(ACommunity) + 500_000 + _communities.Count}");
    }
}
