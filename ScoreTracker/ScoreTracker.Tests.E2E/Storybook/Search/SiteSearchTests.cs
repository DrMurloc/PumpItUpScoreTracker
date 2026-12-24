using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Navigation;
using ScoreTracker.Web.Services.Search;

namespace ScoreTracker.Tests.E2E.Storybook.Search;

[Collection("Storybook")]
public sealed class SiteSearchTests(StorybookFixture storybook)
{
    private const string PageOfWorld = "communities-world";

    private static readonly JsonSerializerOptions Readable =
        new(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly string[] OwnCommunities = { "United States of America", "Canada", "Example Crew" };
    private static readonly string[] Communities = Read<string[]>("communities.json");
    private static readonly MadeUpPerson[] People = Read<MadeUpPerson[]>("people.json");
    private static readonly JsonObject[] Answers = Read<JsonObject[]>("answers.json");

    private static readonly IStringLocalizer<App> Texts = new TextsOfTheTable(new StringLocalizer<App>(
        new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance)));

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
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
        var slowest = (await AskAllAsync(Engine.Chrome)).MaxBy(asked => asked.Got.Milliseconds)!;

        Assert.True(slowest.Got.Milliseconds < 10, $"{slowest.Question} took {slowest.Got.Milliseconds} ms");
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

    private async Task<IReadOnlyList<Asked>> AskAllAsync(Engine engine)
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
                questions = view.Select(row => new { typed = Text(row, "typed"), people = PeopleNamed(Text(row, "typed")).Select(person => new { name = person.Name }) }).ToArray()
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
            .Holding(SearchSong.From(PhoenixTwoSongs.ChartsOn(mix), PhoenixTwoSongs.KoreanNames)).Content);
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

    private sealed record Got(double Milliseconds, string Answer);

    private sealed record Asked(string Question, JsonObject Expected, Got Got);

    private sealed class TextsOfTheTable(IStringLocalizer<App> texts) : IStringLocalizer<App>
    {
        private const string SameInPortuguese = "Rankings";

        public LocalizedString this[string name] =>
            name == SameInPortuguese && CultureInfo.CurrentUICulture.Name == "pt-BR" ? new LocalizedString(name, name) : texts[name];

        public LocalizedString this[string name, params object[] arguments] => texts[name, arguments];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
        {
            return texts.GetAllStrings(includeParentCultures);
        }
    }
}
