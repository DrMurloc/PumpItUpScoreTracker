using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Recaps;

namespace ScoreTracker.Web.Pages.Dev;

public sealed partial class RecapCast(string folder)
{
    public const string Self = "self";
    public const string Stranger = "stranger";
    private const string Player = "0";
    private const int NobodyInTheMocks = 1_000_000;

    private static readonly IReadOnlySet<string> KindsOfYear = new HashSet<string>
    {
        "The Debut", "New Ground", "The Rebuild", "The Holdout", "The Breakthrough", "The Last Dance", "The Climb", "The Comeback",
        "The Upgrade", "The Grudge Match", "The Marathon", "The Cameo", "The Crossover"
    };

    private static readonly MixEnum[] EveryMix = { MixEnum.Phoenix2, MixEnum.Phoenix, MixEnum.Rise, MixEnum.RiseArcade };

    private readonly List<Chart> _charts = new();
    private readonly Lazy<IReadOnlyDictionary<string, string>> _jackets = new(() => JacketsIn(folder));
    private readonly MockedThings _things = new(folder);

    public OpenedRecap? Open(string who, string viewer, bool isFinal = false, bool isLate = false)
    {
        return Seen(who, viewer, isLate) is { } told && told with { IsFinal = isFinal } is { } seen
            ? new OpenedRecap(RecapEditions.Year2026, seen, _charts)
            : null;
    }

    public SeenRecap? Seen(string who, string viewer, bool isLate = false)
    {
        using var cast = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "cast.json")));
        if (!cast.RootElement.TryGetProperty(who, out var told)) return null;

        var people = PeopleSeenBy(viewer, told);
        var plays = new MockedPlays(told, ChartCalled);
        var groups = new MockedGroups(told, IdOf);
        var doors = new MockedDoors(told, ChartCalled, IdOf, _things);
        var start = new MockedStart(told, ChartCalled);
        var known = doors.Known();
        if (start.InItsPlace(isLate, viewer == Self) is { } page)
            return new SeenRecap(IdOf(Player), viewer == Self, people, null) { InItsPlace = page, IsSeenBySomebodySignedIn = viewer != Stranger };

        return new SeenRecap(IdOf(Player), viewer == Self, people, new RecapDeck(Array.Empty<PlainFacts>())
        {
            Hello = start.Hello(), NameGotHereFirst = start.NameGotHereFirst(), Brought = start.Brought(), Ahead = start.Ahead(),
            HardestPass = start.HardestPass(), Next = start.Next(), Cover = CoverOf(told), Goodbye = GoodbyeOf(told),
            Numbers = new MockedNumbers(told, ChartCalled).Read(IsTheCrossover(told)), Year = YearOf(told), Type = TypeOf(told), Early = EarlyOf(told),
            Grudge = plays.Grudge(), Rise = plays.Rise(), OlderMixes = plays.OlderPumps(), CoOps = plays.CoOps(),
            Flag = groups.Flag(), Communities = groups.CommunitySeenBy(viewer) is { } community ? [community] : [], Card = CardOf(told), More = doors.More(), InTheWorld = doors.InTheWorld(),
            TheWholeSet = doors.TheWholeSet(), KnownFrom = new Dictionary<Guid, IReadOnlyList<Guid>> { [Guid.Empty] = known },
            SongsWith = known.Index().ToDictionary(person => person.Item, person => known.Length - person.Index)
        })
        {
            IsSeenBySomebodySignedIn = viewer != Stranger, WorkedOutOn = new DateOnly(2027, 1, 14), Shared = SharedOf(told, groups),
            Summaries = told.GetProperty("people").EnumerateObject().Where(person => people.ContainsKey(IdOf(person.Name)))
                .ToDictionary(person => IdOf(person.Name), person => _things.SummaryOf(person.Value, ChartCalled)),
            Communities = groups.NamesOfCommunities()
        };
    }

    private RecapShared SharedOf(JsonElement told, MockedGroups groups)
    {
        var coOps = MockedDeck.FactsOf(told, "coop");
        return new RecapShared(1_146)
        {
            PlayersOnPhoenix2 = 718, PlayersOnRise = 28, Flags = groups.Flags(), Communities = groups.Communities(),
            PlayersOfEachType = _things.HoldersOf<PlayerType2026>("type"), PlayersOfEachKind = _things.HoldersOf<KindOfYear2026>("year"),
            BadgeHolders = _things.HoldersOf<Badge2026>("badge"), AchievementHolders = _things.HoldersOf<Achievement2026>("achievement"),
            CoOpsByPlayers = coOps is { } passed && passed.TryGetProperty("all", out _) ? MockedPlays.ByPlayers(passed, "all") : new Dictionary<int, int>(),
            CoOpTitleHolders = coOps is { } facts && facts.TryGetProperty("holders", out var holders)
                ? holders.EnumerateArray().Select(rung => rung.GetInt32()).ToArray()
                : Array.Empty<int>()
        };
    }

    private static CoverSlide? CoverOf(JsonElement told)
    {
        if (MockedDeck.SlideOf(told, "cover") == null) return null;

        var mixes = told.GetProperty("facts").GetProperty("games").EnumerateArray().Select(game => MixCalled(game.GetString()))
            .ToArray();
        return new CoverSlide(mixes, IsTheCrossover(told) || mixes.All(mix => mix is MixEnum.Rise or MixEnum.RiseArcade));
    }

    private static bool IsTheCrossover(JsonElement told)
    {
        return told.GetProperty("meta").GetProperty("year").GetString() == "The Crossover";
    }

    private GoodbyeSlide? GoodbyeOf(JsonElement told)
    {
        if (MockedDeck.SlideOf(told, "bye") is not { } slide) return null;

        var facts = told.GetProperty("facts").GetProperty("bye");
        var song = facts.GetProperty("song");
        return new GoodbyeSlide(facts.GetProperty("passes").GetInt32(), song.ValueKind == JsonValueKind.Null
            ? null
            : new LastSong(DateOnly.Parse(slide.GetProperty("say").GetProperty("lines")[0].GetProperty("a")[0]
                .GetProperty("v").GetString()!, CultureInfo.InvariantCulture), ChartOf(song)));
    }

    private YearSlide? YearOf(JsonElement told)
    {
        if (MockedDeck.SlideOf(told, "year") is not { } slide) return null;

        var what = new MockedYear(told.GetProperty("facts").GetProperty("year"), slide.GetProperty("say"), ChartCalled).Read();
        var name = slide.GetProperty("say").GetProperty("title").GetProperty("k").GetString();
        return new YearSlide(what, _things.HoldersOf<KindOfYear2026>("year"), told.GetProperty("people").EnumerateObject()
            .Where(person => person.Name != Player && person.Value.TryGetProperty("year", out var year) && year.GetString() == name)
            .Select(person => IdOf(person.Name)).ToArray());
    }

    private TypeSlide? TypeOf(JsonElement told)
    {
        if (!told.GetProperty("facts").TryGetProperty("type", out var facts) || !facts.TryGetProperty("type", out var type)
                                                                              || type.ValueKind == JsonValueKind.Null) return null;

        var habits = (facts.TryGetProperty("behind", out var behind) ? behind.EnumerateArray() : []).Select(habit => new Habit(
            (BadgeProof)new MockedProofs(ChartCalled).Read(habit.GetProperty("name").GetString()!, habit.GetProperty("say"), MostPeopleAt(habit)),
            habit.GetProperty("ahead").GetDouble() / 100)).ToArray();
        var played = MockedDeck.SlideOf(told, "type")!.Value.GetProperty("say").GetProperty("lines")[1].GetProperty("a").EnumerateArray()
            .Select(value => value.TryGetProperty("v", out var number) && number.ValueKind == JsonValueKind.Number ? (int)number.GetDouble() : 0)
            .ToArray();
        return new TypeSlide(MockedDeck.Named<PlayerType2026>(type.GetString()!), habits,
            facts.GetProperty("counts").EnumerateObject().ToDictionary(count => MockedDeck.Named<PlayerType2026>(count.Name), count => count.Value.GetInt32()),
            KnownOf(facts)) { WithoutAHabit = habits.Length == 0 ? new WhatTheyPlayed(played[0], played[1], played[2], played[3]) : null };
    }

    private static EarlySlide? EarlyOf(JsonElement told)
    {
        return MockedDeck.SlideOf(told, "type") is { } slide && slide.GetProperty("say").GetProperty("lines") is var lines && lines.GetArrayLength() == 1
            ? new EarlySlide()
            : null;
    }

    private CardSlide? CardOf(JsonElement told)
    {
        return MockedDeck.SlideOf(told, "card") is { } slide
            ? new CardSlide(slide.GetProperty("say").GetProperty("lines").EnumerateArray().Skip(1)
                .Where(line => !KindsOfYear.Contains(line.GetProperty("name").GetProperty("k").GetString()!))
                .Select(line => new MockedProofs(ChartCalled).Read(line.GetProperty("name").GetProperty("k").GetString()!, line)).ToArray())
            : null;
    }

    private static Guid[] KnownOf(JsonElement facts)
    {
        var named = facts.GetProperty("same").EnumerateArray().Select(person => IdOf(person.GetRawText())).ToArray();
        return named.Concat(Enumerable.Range(NobodyInTheMocks, facts.GetProperty("known").GetInt32() - named.Length)
            .Select(id => IdOf($"{id}"))).ToArray();
    }

    private static double? MostPeopleAt(JsonElement habit)
    {
        return habit.GetProperty("bar") is { ValueKind: JsonValueKind.Object } bar && bar.TryGetProperty("most", out var most)
            ? most.GetDouble()
            : null;
    }

    private static Dictionary<Guid, RecapPerson> PeopleSeenBy(string viewer, JsonElement told)
    {
        return told.GetProperty("people").EnumerateObject()
            .Where(person => person.Name == Player || viewer == Self
                             || person.Value.GetProperty("seen").GetProperty(viewer).GetBoolean())
            .Select(person => new RecapPerson(IdOf(person.Name),
                (person.Name == Player ? told : person.Value).GetProperty("name").GetString()!,
                person.Value.GetProperty("face").GetString() is { Length: > 0 } face ? InTheKit($"faces/{face}.webp") : null)
                { Country = person.Value.TryGetProperty("flag", out var flag) ? flag[0].GetString() : null })
            .ToDictionary(person => person.Id);
    }

    private Guid ChartOf(JsonElement chart)
    {
        return Chart(chart.GetProperty("name").GetString()!, Enum.Parse<ChartType>(chart.GetProperty("type").GetString()!),
            chart.GetProperty("level").GetInt32());
    }

    private Guid ChartCalled(string label)
    {
        var said = Label().Match(label);
        return !said.Success ? Chart(label, ChartType.Single, 1)
            : said.Groups["players"].Success ? Chart(said.Groups["song"].Value, ChartType.CoOp, int.Parse(said.Groups["players"].Value))
            : Chart(said.Groups["song"].Value, said.Groups["type"].Value switch
            {
                "S" => ChartType.Single,
                "HD" => ChartType.HalfDouble,
                _ => ChartType.Double
            }, int.Parse(said.Groups["level"].Value));
    }

    private Guid Chart(string name, ChartType type, int level)
    {
        var id = new Guid(_charts.Count + 1, 0, 0, new byte[8]);
        var jacket = _jackets.Value.GetValueOrDefault(Bare(name));
        var song = new Song(name, SongType.Arcade, jacket == null ? new Uri(string.Empty, UriKind.Relative) : InTheKit($"jackets/{jacket}.jpg"),
            TimeSpan.Zero, name, null);
        _charts.AddRange(EveryMix.Select(mix => new Chart(id, mix, song, type, DifficultyLevel.From(level), mix, null, null)));
        return id;
    }

    private static Guid IdOf(string person)
    {
        return new Guid(int.Parse(person), 0, 0, new byte[8]);
    }

    private static MixEnum MixCalled(string? name)
    {
        return Enum.GetValues<MixEnum>().Single(mix => mix.GetName() == name);
    }

    private static Uri InTheKit(string file)
    {
        return new Uri($"/Dev/Recap/kit?handler=Picture&file={file}", UriKind.Relative);
    }

    private static IReadOnlyDictionary<string, string> JacketsIn(string folder)
    {
        using var jackets = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "jackets.json")));
        var byName = new Dictionary<string, string>();
        foreach (var jacket in jackets.RootElement.EnumerateObject())
            byName.TryAdd(Bare(jacket.Name), jacket.Value.GetString()!);
        return byName;
    }

    private static string Bare(string song)
    {
        var name = KindOfCut().Replace(Guests().Replace(song, string.Empty).ToLowerInvariant(), "$1");
        return string.Concat(name.Where(letter => letter is (>= 'a' and <= 'z') or (>= '0' and <= '9') or >= '\u3040'));
    }

    [GeneratedRegex(@" \(?(?:feat|ft)\.? .*?(?=\)| - |$)\)?", RegexOptions.IgnoreCase, 10_000)]
    private static partial Regex Guests();

    [GeneratedRegex(@"^(?<song>.*?) (?:(?<type>S|HD|D)(?<level>\d{1,2})|Co-?op [×x](?<players>\d))$", RegexOptions.IgnoreCase, 10_000)]
    private static partial Regex Label();

    [GeneratedRegex(" - (short cut|full song|remix) -", RegexOptions.None, 10_000)]
    private static partial Regex KindOfCut();
}
