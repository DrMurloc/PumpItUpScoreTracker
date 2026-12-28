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

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "SEARCH-015")]
    [Trait("Verifies", "SEARCH-016")]
    [Trait("Verifies", "SEARCH-017")]
    [Trait("Verifies", "SEARCH-018")]
    [Trait("Verifies", "SEARCH-019")]
    [Trait("Verifies", "SEARCH-020")]
    [Trait("Verifies", "SEARCH-021")]
    [Trait("Verifies", "SEARCH-023")]
    [Trait("Verifies", "SEARCH-024")]
    public async Task EverythingPeopleTypeGetsItsAnswer(Engine engine)
    {
        var wrong = (await AskAllAsync(engine))
            .Where(asked => !JsonNode.DeepEquals(asked.Expected, JsonNode.Parse(asked.Got.Answer)))
            .Select(asked => $"{asked.Question}\n  wants {asked.Expected.ToJsonString(Readable)}\n  gets  {asked.Got.Answer}")
            .ToArray();

        Assert.True(wrong.Length == 0, $"{wrong.Length} of {Answers.Length} answers are wrong:\n{string.Join('\n', wrong)}");
    }

    [Fact]
    public async Task AnAnswerOverAllOfPhoenixTwoTakesUnderTenMilliseconds()
    {
        const double ten = 10;

        var slowest = (await AskAllAsync(Engine.Chrome, ten)).MaxBy(asked => asked.Got.Milliseconds)!;

        Assert.True(slowest.Got.Milliseconds < ten, $"{slowest.Question} took {slowest.Got.Milliseconds} ms");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-017")]
    public async Task EveryWordThatFoundASettingByItsOldNameStillFindsItInEveryLanguage()
    {
        var page = await OpenAsync(Engine.Chrome);
        var lost = new List<string>();
        foreach (var language in SupportedCultures.Codes())
            lost.AddRange(await page.EvaluateAsync<string[]>("""
                ({ songs, before, now, language }) => {
                    const over = destinations => siteSearch.over({ songs: JSON.parse(songs), destinations: JSON.parse(destinations) });
                    const [old, current] = [over(before), over(now)];
                    const finds = (search, typed, id) => {
                        const { answer, sections } = search.ask(typed);
                        return [answer, ...sections.flatMap(({ rows }) => rows)].some(row => row?.id === id);
                    };
                    const wordsOf = ({ name, words, english }) => [name, ...name.split(/[\s&-]+/), ...words, ...(english ? wordsOf(english) : [])];
                    const partsOf = name => /[^\x00-\u024f]/.test(name) ? [...name].flatMap((_, from) => [2, 3, 4, 5, 6].map(length => name.slice(from, from + length))) : [];
                    return JSON.parse(before).pages.filter(({ to }) => to.startsWith('/Account')).flatMap(({ id, ...row }) =>
                        [...new Set([...wordsOf(row), ...partsOf(row.name)])].filter(typed => finds(old, typed, id) && !finds(current, typed, id)).map(typed => `${language} ${id}: ${typed}`));
                }
                """, new { songs = Songs(MixEnum.Phoenix2), before = SettingsIn(language, false), now = SettingsIn(language, true), language }));

        await page.CloseAsync();
        Assert.True(lost.Count == 0, $"{lost.Count} words are lost:\n{string.Join('\n', lost)}");
    }

    [Theory]
    [InlineData("zerom", "undefined", null, "", false)]
    [InlineData("zerom", "[{ name: 'ZEROMISS' }]", "ZEROMISS", "", false)]
    [InlineData("gargoyle", "[{ name: 'GARGOYLEFAN' }]", "Gargoyle", "Gargoyle - FULL SONG -, GARGOYLEFAN", false)]
    [InlineData("rgoyle", "[{ name: 'RGOYLE' }]", null, "Gargoyle, Gargoyle - FULL SONG -, RGOYLE", false)]
    [InlineData("gargoil", "undefined", null, "", false)]
    [InlineData("gargoil", "null", null, "Gargoyle, Gargoyle - FULL SONG -", true)]
    [InlineData("gargoil", "[{ name: 'GARGOILE' }]", "GARGOILE", "", false)]
    public async Task PeopleComeLateAndNeverTakeTheMarkedRowFromWhatWasThereFirst(string typed, string people,
        string? answer, string below, bool isClosest)
    {
        var page = await OpenAsync(Engine.Chrome);

        var got = await page.EvaluateAsync<string[]>($$"""
            ({ songs, destinations }) => {
                const search = siteSearch.over({ songs: JSON.parse(songs), destinations: JSON.parse(destinations) });
                const { answer, sections, isClosest } = search.ask('{{typed}}', {{people}});
                return [answer?.name ?? '', sections.flatMap(({ rows }) => rows.map(row => row.name)).join(', '), String(isClosest)];
            }
            """, new { songs = Songs(MixEnum.Phoenix2), destinations = DestinationsOf(MixEnum.Phoenix2, false, "en-US") });

        Assert.Equal([answer ?? "", below, isClosest ? "true" : "false"], got);
        await page.CloseAsync();
    }

    [Fact]
    public async Task ALinkToAllOfThemIsOnlyThereWhenTheChartsPageFindsThemAll()
    {
        var page = await OpenAsync(Engine.Chrome);

        var links = await page.EvaluateAsync<string[]>("""
            ({ songs, destinations }) => {
                const search = siteSearch.over({ songs: JSON.parse(songs), destinations: JSON.parse(destinations) });
                return ['love', 'lové'].map(typed => {
                    const { all } = search.ask(typed).sections.find(({ kind }) => kind === 'songs');
                    return all ? `${all.count > 5} ${all.to}` : 'none';
                });
            }
            """, new { songs = Songs(MixEnum.Phoenix2), destinations = DestinationsOf(MixEnum.Phoenix2, false, "en-US") });

        Assert.Equal(["true /Charts?Song=love", "none"], links);
        await page.CloseAsync();
    }

    [Theory]
    [InlineData(MixEnum.Rise, "conflict hd18", "Conflict hd18", "")]
    [InlineData(MixEnum.Rise, "conflict d18", "Conflict hd18", "")]
    [InlineData(MixEnum.Rise, "conflict hd25", "Conflict No HD25", "")]
    [InlineData(MixEnum.Rise, "hd18", "d18", "Conflict hd18")]
    [InlineData(MixEnum.XX, "conflict dp10", "Conflict dp10", "")]
    [InlineData(MixEnum.XX, "sp5", "Canon-D sp5", "")]
    [InlineData(MixEnum.XX, "conflict d", "Conflict d18", "")]
    [InlineData(MixEnum.Prex3, "csikos hard", "Csikos Post s8", "")]
    [InlineData(MixEnum.Prex3, "csikos post hard 8", "Csikos Post s8", "")]
    [InlineData(MixEnum.Prex3, "crazy", "Csikos Post s9", "")]
    [InlineData(MixEnum.Prex3, "!", "! s6", "")]
    [InlineData(MixEnum.Prex3, "! normal", "! s6", "")]
    public async Task ADifficultyIsReadTheWayTheMixShowsIt(MixEnum mix, string typed, string answer, string below)
    {
        var found = Assert.Single(await AskAsync(mix, SmallCatalogs[mix], typed));

        Assert.Equal((answer, below), (found.Answer, string.Join(", ", found.Below)));
    }

    [Theory]
    [Trait("Verifies", "SEARCH-004")]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Prex3)]
    public async Task WhatTodaysSearchFindsByADifficultyIsFoundHereToo(MixEnum mix)
    {
        var charts = SmallCatalogs[mix];
        var today = ChartSearchIndex.Build(charts);
        var typed = charts.SelectMany(chart => Enumerable.Range(1, chart.DifficultyDisplay.Length)
                .Select(length => chart.DifficultyDisplay[..length].Trim().ToLowerInvariant())
                .SelectMany(difficulty => new[] { difficulty, $"{chart.Song.Name} {difficulty}" })
                .Append(chart.Level.ToString()))
            .Distinct().ToArray();

        var answers = await AskAsync(mix, charts, typed);

        var missing = typed.Zip(answers).Where(asked => !asked.Second.HasAFolder)
            .SelectMany(asked => today.SearchNames(asked.First).Select(name => today.ByName[name]).Where(chart => IsNoMiddleOfAWord(asked.First, chart))
                .Select(chart => chart.Song.Name.ToString()).Distinct()
                .Where(song => !asked.Second.Songs.Contains(song)).Select(song => $"\"{asked.First}\" misses {song}"))
            .ToArray();
        Assert.True(missing.Length == 0, string.Join('\n', missing));
        Assert.True(typed.Length > 20);
    }

    private static bool IsNoMiddleOfAWord(string typed, Chart chart)
    {
        return char.IsDigit(typed[0]) || $" {ChartSearchIndex.NameOf(chart)}".Contains($" {typed}", StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    public async Task WhatSeeAllPromisesLeavesOutTheGhostChartsTheChartsPageDoesNotList()
    {
        var charts = Enumerable.Range(1, 8).Select(song => ChartOn(MixEnum.Rise, $"Love {song}", ChartType.Single, 19) with { IsGhost = song > 6 })
            .Append(ChartOn(MixEnum.Rise, "Love 1", ChartType.HalfDouble, 22) with { IsGhost = true }).ToArray();

        var answers = await AskAsync(MixEnum.Rise, charts, "s19", "love", "love 7", "d22");

        Assert.Equal(["6 /Charts?Type=Single&LevelMin=19&LevelMax=19", "6 /Charts?Song=love", "", ""], answers.Select(found => found.All));
        Assert.Equal("Love 7", answers[2].Answer.Split(" s")[0]);
        Assert.Equal(["Love 1 hd22"], answers[3].Below);
    }

    private static readonly IReadOnlyDictionary<MixEnum, Chart[]> SmallCatalogs = new Dictionary<MixEnum, Chart[]>
    {
        [MixEnum.Rise] =
        [
            ChartOn(MixEnum.Rise, "Conflict", ChartType.Single, 20), ChartOn(MixEnum.Rise, "Conflict", ChartType.HalfDouble, 18),
            ChartOn(MixEnum.Rise, "Gargoyle", ChartType.HalfDouble, 21)
        ],
        [MixEnum.XX] =
        [
            ChartOn(MixEnum.XX, "Conflict", ChartType.Double, 18), ChartOn(MixEnum.XX, "Conflict", ChartType.DoublePerformance, 10),
            ChartOn(MixEnum.XX, "Canon-D", ChartType.SinglePerformance, 5), ChartOn(MixEnum.XX, "Canon-D", ChartType.CoOp, 2),
            ChartOn(MixEnum.XX, "Gargoyle", ChartType.Single, 21)
        ],
        [MixEnum.Prex3] =
        [
            ChartOn(MixEnum.Prex3, "Csikos Post", ChartType.Single, 6, LegacySlot.Normal),
            ChartOn(MixEnum.Prex3, "Csikos Post", ChartType.Single, 8, LegacySlot.Hard),
            ChartOn(MixEnum.Prex3, "Csikos Post", ChartType.Single, 9, LegacySlot.Crazy),
            ChartOn(MixEnum.Prex3, "!", ChartType.Single, 6, LegacySlot.Normal),
            ChartOn(MixEnum.Prex3, "Bee", ChartType.Single, 5, LegacySlot.AnotherHard),
            ChartOn(MixEnum.Prex3, "Bee", ChartType.HalfDouble, 7)
        ]
    };

    private static Chart ChartOn(MixEnum mix, string song, ChartType type, int level, LegacySlot? slot = null)
    {
        return new Chart(Guid.NewGuid(), mix, new Song(song, SongType.Arcade, new Uri("https://piu.test/jacket.png"),
            TimeSpan.FromMinutes(2), "Artist", null), type, level, mix, null, null, slot);
    }

    private async Task<IReadOnlyList<Found>> AskAsync(MixEnum mix, IReadOnlyList<Chart> charts, params string[] typed)
    {
        var page = await OpenAsync(Engine.Chrome);
        var found = await page.EvaluateAsync<JsonElement>("""
            ({ songs, destinations, typed }) => {
                const search = siteSearch.over({ songs: JSON.parse(songs), destinations: JSON.parse(destinations) });
                const say = row => row.kind === 'folder' ? row.code
                    : `${row.name} ${row.without ? `No ${row.without}` : (row.chart ?? row.charts[0]).code}`;
                return typed.map(text => {
                    const { answer, sections } = search.ask(text);
                    const songsFound = sections.find(({ kind }) => kind === 'songs');
                    const rows = [answer, ...sections.flatMap(section => section.rows)].filter(Boolean);
                    return {
                        answer: answer ? say(answer) : '',
                        below: (songsFound?.rows ?? []).map(say),
                        all: songsFound?.all ? `${songsFound.all.count} ${songsFound.all.to}` : '',
                        songs: rows.filter(({ kind }) => kind === 'song').map(({ name }) => name),
                        hasAFolder: rows.some(({ kind }) => kind === 'folder')
                    };
                });
            }
            """, new
        {
            songs = Encoding.UTF8.GetString(SearchFile.Holding(SearchSong.From(charts, new Dictionary<Name, Name>(), GlowingCharts.None)).Content),
            destinations = Encoding.UTF8.GetString(SearchFile.Holding(new SearchDestinationsBuilder(Texts, mix, "en-US")
                .Build([], false, charts, [])).Content),
            typed
        });
        await page.CloseAsync();
        return found.Deserialize<Found[]>(Readable)!;
    }

    private async Task<IReadOnlyList<Asked>> AskAllAsync(Engine engine, double? within = null)
    {
        var page = await OpenAsync(engine);
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Path = PhoenixTwoSongs.PathTo("ask.js") });
        var all = new List<Asked>();
        foreach (var view in Answers.GroupBy(row => (Mix: Text(row, "mix"), SignedIn: (bool)row["signedIn"]!, Language: Text(row, "language"))))
        {
            Assert.True(ChartSlugs.TryParseMixSlug(view.Key.Mix, out var mix));
            var got = await page.EvaluateAsync<JsonElement>("view => askAll(view)", new
            {
                songs = Songs(mix),
                destinations = DestinationsOf(mix, view.Key.SignedIn, view.Key.Language),
                ownCommunities = view.Key.SignedIn ? OwnCommunities : [],
                questions = view.Select(row => new { typed = Text(row, "typed"), people = PeopleNamed(Text(row, "typed")).Select(person => new { name = person.Name }) }).ToArray(),
                within
            });
            all.AddRange(view.Zip(got.Deserialize<Got[]>(Readable)!, (row, answer) => new Asked($"\"{Text(row, "typed")}\" on {view.Key}", WithoutTheQuestion(row), answer)));
        }

        await page.CloseAsync();
        return all;
    }

    private async Task<IPage> OpenAsync(Engine engine)
    {
        var page = await storybook.BlankAsync(engine, new BrowserNewPageOptions(), _ => { });
        await page.AddScriptTagAsync(new PageAddScriptTagOptions { Path = PhoenixTwoSongs.PathTo("site-search.js") });
        return page;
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

    private static string SettingsIn(string language, bool isAccountPageOn)
    {
        var viewer = new DestinationViewer(true, true, toggle => isAccountPageOn || toggle != FeatureToggle.AccountPage);
        return Encoding.UTF8.GetString(SearchFile.Holding(new SearchDestinationsBuilder(Texts, MixEnum.Phoenix2, language).Build(
            Destinations.Offered(MixEnum.Phoenix2, viewer).Select(d => d.WhereItIsFor(viewer)), true, PhoenixTwoSongs.ChartsOn(MixEnum.Phoenix2), Communities)).Content);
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

    private sealed record Found(string Answer, string[] Below, string All, string[] Songs, bool HasAFolder);

    private sealed record Got(double Milliseconds, string Answer);

    private sealed record Asked(string Question, JsonObject Expected, Got Got);
}
