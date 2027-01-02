using ScoreTracker.Components;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Navigation;
using ScoreTracker.Web.Services.Search;

namespace ScoreTracker.Tests.E2E.Storybook.Search;

public sealed class SiteSearchTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>
{
    private const string PageOfWorld = "communities-world";

    private static readonly JsonSerializerOptions Readable =
        new(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly string[] OwnCommunities = { "United States of America", "Canada", "Example Crew" };
    private static readonly string[] Communities = Read<string[]>("communities.json");
    private static readonly MadeUpPerson[] People = Read<MadeUpPerson[]>("people.json");
    private static readonly JsonObject[] Answers = Read<JsonObject[]>("answers.json");

    private static readonly IStringLocalizer<App> Texts = new StringLocalizer<App>(
        new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance));

    [Fact]
    [Trait("Verifies", "SEARCH-015")]
    [Trait("Verifies", "SEARCH-016")]
    [Trait("Verifies", "SEARCH-017")]
    [Trait("Verifies", "SEARCH-018")]
    [Trait("Verifies", "SEARCH-019")]
    [Trait("Verifies", "SEARCH-020")]
    [Trait("Verifies", "SEARCH-021")]
    [Trait("Verifies", "SEARCH-023")]
    [Trait("Verifies", "SEARCH-024")]
    [Trait("Verifies", "SEARCH-029")]
    [Trait("Verifies", "GHOST-002")]
    public async Task EverythingPeopleTypeGetsItsAnswer()
    {
        var page = await storybook.BlankAsync(Engine.Chrome, new BrowserNewPageOptions(), _ => { });
        foreach (var script in new[] { "site-search.js", "ask.js" }) await page.AddScriptTagAsync(new PageAddScriptTagOptions { Path = PhoenixTwoSongs.PathTo(script) });

        Asked[] all = [.. await AskTheTableAsync(page), .. await AskOnSmallMixesAsync(page), .. await AskWhilePlayersAreOnTheirWayAsync(page)];
        await page.CloseAsync();

        var wrong = all.Where(asked => !JsonNode.DeepEquals(asked.Expected, JsonNode.Parse(asked.Answer))).Select(asked => $"{asked.Question}\n  wants {asked.Expected.ToJsonString(Readable)}\n  gets  {asked.Answer}").ToArray();
        Assert.True(wrong.Length == 0, $"{wrong.Length} of {all.Length} answers are wrong:\n{string.Join('\n', wrong)}");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-026")]
    [Trait("Verifies", "CPAGE-001")]
    public async Task EveryBallLeadsToItsChartsOwnAddress()
    {
        Chart[] charts =
        [
            ChartOn(MixEnum.Infinity, "Conflict", ChartType.Single, 9) with { Home = new ChartHome(MixEnum.Prex3, 9, LegacySlot.Crazy) },
            ChartOn(MixEnum.Infinity, "Conflict", ChartType.Single, 20) with { Home = new ChartHome(MixEnum.Phoenix, 20) },
            ChartOn(MixEnum.Infinity, "Conflict", ChartType.Single, 21) with { Home = new ChartHome(MixEnum.Phoenix, 22) }, ChartOn(MixEnum.Infinity, "Conflict", ChartType.Double, 23)
        ];
        var page = await storybook.BlankAsync(Engine.Chrome, new BrowserNewPageOptions(), _ => { });
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Path = PhoenixTwoSongs.PathTo("site-search.js") });

        var links = await page.EvaluateAsync<string[]>("""
            ({ songs, destinations }) => siteSearch.over({ songs: JSON.parse(songs), destinations: JSON.parse(destinations) })
                .ask('conflict').answer.charts.map(chart => chart.to)
            """, new
        {
            songs = Encoding.UTF8.GetString(SearchFile.Holding(SearchSong.From(charts, new Dictionary<Name, Name>(), GlowingCharts.None)).Content),
            destinations = Encoding.UTF8.GetString(SearchFile.Holding(new SearchDestinationsBuilder(Texts, MixEnum.Infinity, "en-US").Build([], false, charts, [])).Content)
        });
        await page.CloseAsync();

        Assert.Equal(charts.Select(chart => chart.CanonicalPath()), links);
    }

    private static readonly (MixEnum Mix, Chart[] Charts, (string Typed, string Answer, string Below, string All)[] Questions)[] SmallMixes =
    [
        (MixEnum.Rise,
            [ChartOn(MixEnum.Rise, "Conflict", ChartType.Single, 20), ChartOn(MixEnum.Rise, "Conflict", ChartType.HalfDouble, 18), ChartOn(MixEnum.Rise, "Gargoyle", ChartType.HalfDouble, 21)],
            [("conflict hd18", "Conflict hd18", "", ""), ("conflict d18", "Conflict hd18", "", ""), ("conflict hd25", "Conflict No HD25", "", ""), ("hd18", "d18", "Conflict hd18", "1 /Charts?Type=HalfDouble&LevelMin=18&LevelMax=18")]),
        (MixEnum.XX,
            [
                ChartOn(MixEnum.XX, "Conflict", ChartType.Double, 18), ChartOn(MixEnum.XX, "Conflict", ChartType.DoublePerformance, 10), ChartOn(MixEnum.XX, "Canon-D", ChartType.SinglePerformance, 5),
                ChartOn(MixEnum.XX, "Canon-D", ChartType.CoOp, 2), ChartOn(MixEnum.XX, "Gargoyle", ChartType.Single, 21)
            ],
            [("conflict dp10", "Conflict dp10", "", ""), ("sp5", "Canon-D sp5", "", ""), ("conflict d", "Conflict d18", "", "")]),
        (MixEnum.Prex3,
            [
                ChartOn(MixEnum.Prex3, "Csikos Post", ChartType.Single, 6, LegacySlot.Normal), ChartOn(MixEnum.Prex3, "Csikos Post", ChartType.Single, 8, LegacySlot.Hard), ChartOn(MixEnum.Prex3, "Csikos Post", ChartType.Single, 9, LegacySlot.Crazy),
                ChartOn(MixEnum.Prex3, "!", ChartType.Single, 6, LegacySlot.Normal), ChartOn(MixEnum.Prex3, "Bee", ChartType.Single, 5, LegacySlot.AnotherHard), ChartOn(MixEnum.Prex3, "Bee", ChartType.HalfDouble, 7)
            ],
            [("csikos hard", "Csikos Post s8", "", ""), ("csikos post hard 8", "Csikos Post s8", "", ""), ("crazy", "Csikos Post s9", "", ""), ("!", "! s6", "", ""), ("! normal", "! s6", "", "")]),
        (MixEnum.Rise,
            [.. Enumerable.Range(1, 8).Select(song => ChartOn(MixEnum.Rise, $"Love {song}", ChartType.Single, 19) with { IsGhost = song > 6 }), ChartOn(MixEnum.Rise, "Love 1", ChartType.HalfDouble, 22) with { IsGhost = true }],
            [("s19", "s19", "Love 1 s19, Love 2 s19, Love 3 s19, Love 4 s19", "6 /Charts?Type=Single&LevelMin=19&LevelMax=19"), ("love 7", "Love 7 s19", "", ""), ("d22", "d22", "Love 1 hd22", "")])
    ];

    private static Chart ChartOn(MixEnum mix, string song, ChartType type, int level, LegacySlot? slot = null)
    {
        return new Chart(Guid.NewGuid(), mix, new Song(song, SongType.Arcade, new Uri("https://piu.test/jacket.png"),
            TimeSpan.FromMinutes(2), "Artist", null), type, level, mix, null, null, slot);
    }

    private static readonly (string Typed, string? Players, string Answer, string Below, bool IsClosest)[] WhilePlayersAreOnTheirWay =
    [
        ("zerom", "?", "", "", false), ("zerom", "ZEROMISS", "ZEROMISS", "", false), ("gargoyle", "GARGOYLEFAN", "Gargoyle", "Gargoyle - FULL SONG -, GARGOYLEFAN", false), ("rgoyle", "RGOYLE", "", "Gargoyle, Gargoyle - FULL SONG -, RGOYLE", false),
        ("gargoil", "?", "", "", false), ("gargoil", null, "", "Gargoyle, Gargoyle - FULL SONG -", true), ("gargoil", "GARGOILE", "GARGOILE", "", false)
    ];

    private static async Task<IReadOnlyList<Asked>> AskWhilePlayersAreOnTheirWayAsync(IPage page)
    {
        var answers = await page.EvaluateAsync<string[]>("""
            ({ songs, destinations, questions }) => {
                const search = siteSearch.over({ songs: JSON.parse(songs), destinations: JSON.parse(destinations) });
                return questions.map(({ typed, players }) => {
                    const { answer, sections, isClosest } = search.ask(typed, players === '?' ? undefined : players && [{ name: players }]);
                    return JSON.stringify([answer?.name ?? '', sections.flatMap(({ rows }) => rows.map(row => row.name)).join(', '), isClosest]);
                });
            }
            """, new
        {
            songs = Songs(MixEnum.Phoenix2), destinations = DestinationsOf(MixEnum.Phoenix2, false, "en-US"), questions = WhilePlayersAreOnTheirWay.Select(row => new { typed = row.Typed, players = row.Players }).ToArray()
        });
        return WhilePlayersAreOnTheirWay.Zip(answers, (row, answer) => new Asked($"\"{row.Typed}\" with players {row.Players ?? "out of reach"}", new JsonArray(row.Answer, row.Below, row.IsClosest), answer)).ToArray();
    }

    private static async Task<IReadOnlyList<Asked>> AskOnSmallMixesAsync(IPage page)
    {
        var all = new List<Asked>();
        foreach (var (mix, charts, questions) in SmallMixes)
        {
            var answers = await page.EvaluateAsync<string[]>("""
                ({ songs, destinations, typed }) => {
                    const search = siteSearch.over({ songs: JSON.parse(songs), destinations: JSON.parse(destinations) });
                    const say = row => row.kind === 'folder' ? row.code : `${row.name} ${row.without ? `No ${row.without}` : (row.chart ?? row.charts[0]).code}`;
                    return typed.map(text => {
                        const { answer, sections } = search.ask(text), found = sections.find(({ kind }) => kind === 'songs');
                        return JSON.stringify([answer ? say(answer) : '', (found?.rows ?? []).map(say).join(', '), found?.all ? `${found.all.count} ${found.all.to}` : '']);
                    });
                }
                """, new
            {
                songs = Encoding.UTF8.GetString(SearchFile.Holding(SearchSong.From(charts, new Dictionary<Name, Name>(), GlowingCharts.None)).Content),
                destinations = Encoding.UTF8.GetString(SearchFile.Holding(new SearchDestinationsBuilder(Texts, mix, "en-US").Build([], false, charts, [])).Content), typed = questions.Select(row => row.Typed).ToArray()
            });
            all.AddRange(questions.Zip(answers, (row, answer) => new Asked($"\"{row.Typed}\" on a small {mix}", new JsonArray(row.Answer, row.Below, row.All), answer)));
        }

        return all;
    }

    private static async Task<IReadOnlyList<Asked>> AskTheTableAsync(IPage page)
    {
        var all = new List<Asked>();
        foreach (var view in Answers.GroupBy(row => (Mix: Text(row, "mix"), SignedIn: (bool)row["signedIn"]!, Language: Text(row, "language"))))
        {
            Assert.True(ChartSlugs.TryParseMixSlug(view.Key.Mix, out var mix));
            var got = await page.EvaluateAsync<JsonElement>("view => askAll(view)", new
            {
                songs = Songs(mix),
                destinations = DestinationsOf(mix, view.Key.SignedIn, view.Key.Language),
                elsewhere = Encoding.UTF8.GetString(OtherMixes.FileBeside(mix).Content),
                ownCommunities = view.Key.SignedIn ? OwnCommunities : [],
                questions = view.Select(row => new { typed = Text(row, "typed"), people = PeopleNamed(Text(row, "typed")).Select(person => new { name = person.Name }) }).ToArray()
            });
            all.AddRange(view.Zip(got.Deserialize<Got[]>(Readable)!, (row, answer) => new Asked($"\"{Text(row, "typed")}\" on {view.Key}", WithoutTheQuestion(row), answer.Answer)));
        }

        return all;
    }

    private static string Songs(MixEnum mix)
    {
        return Encoding.UTF8.GetString(SearchFile
            .Holding(SearchSong.From(PhoenixTwoSongs.ChartsOn(mix), PhoenixTwoSongs.KoreanNames, GlowingCharts.None)).Content);
    }

    private static string DestinationsOf(MixEnum mix, bool isSignedIn, string language)
    {
        var offered = Destinations.Offered(mix, new DestinationViewer(isSignedIn, isSignedIn, _ => true)).ToHashSet();
        return Encoding.UTF8.GetString(SearchFile.Holding(new SearchDestinationsBuilder(Texts, mix, language).Build(
            Destinations.All.Where(d => offered.Contains(d) || d.Id == PageOfWorld), isSignedIn,
            PhoenixTwoSongs.ChartsOn(mix), Communities)).Content);
    }

    private static MadeUpPerson[] PeopleNamed(string typed)
    {
        bool Has(string text) => text.Contains(typed, StringComparison.OrdinalIgnoreCase);
        return People.Where(person => Has(person.Name) || Has(person.Tag))
            .OrderBy(person => person.Name, StringComparer.OrdinalIgnoreCase).Take(3).ToArray();
    }

    private static JsonObject WithoutTheQuestion(JsonObject row)
    {
        var answer = (JsonObject)row.DeepClone();
        foreach (var part in new[] { "typed", "mix", "signedIn", "language" }) answer.Remove(part);
        return answer;
    }

    private static string Text(JsonObject row, string part)
    {
        return (string)row[part]!;
    }

    private static T Read<T>(string file)
    {
        return JsonSerializer.Deserialize<T>(File.ReadAllText(PhoenixTwoSongs.PathTo(file)), Readable)!;
    }

    private sealed record MadeUpPerson(string Name, string Tag);

    private sealed record Got(string Answer);

    private sealed record Asked(string Question, JsonNode Expected, string Answer);
}
