using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.ChartDetails;
using ScoreTracker.Web.Components.ChartList;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartListPageTests : ComponentTestBase
{
    private static readonly string[] Everything = ["stepArtist", "skill", "passDifficulty", "scoringLevel", "nps", "bpm"];
    private static readonly Guid Reader = Guid.NewGuid();

    private readonly DefaultHttpContext _request = new();
    private readonly List<GetChartListQuery> _asked = [];
    private readonly List<string> _players = [];
    private readonly HashSet<Guid> _toDo = [];
    private readonly HashSet<Guid> _passed = [];
    private Func<GetChartListQuery, Task<ChartListPage>> _answers;
    private bool _isLive;

    public ChartListPageTests()
    {
        _answers = query => Task.FromResult(PageOf(query, Found()));
        Toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        CurrentUser.SetupGet(c => c.User).Returns(new User(Reader, "PlayerOne", true, null, new Uri("https://piu.test/avatar.png"), null));
        SignIn();
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartListQuery>(), It.IsAny<CancellationToken>())).Returns((IRequest<ChartListPage> query, CancellationToken _) =>
        {
            _asked.Add((GetChartListQuery)query);
            return _answers((GetChartListQuery)query);
        });
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayersChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<PlayersCharts> query, CancellationToken _) =>
        {
            _players.Add(((GetPlayersChartsQuery)query).UserId.ToString());
            return new PlayersCharts(_toDo.ToHashSet(), new HashSet<Guid>(), _passed.ToHashSet(), new HashSet<Guid>(), _passed.ToHashSet());
        });
        Services.AddMemoryCache();
        Services.AddLogging();
        Services.AddSingleton<OpenedLists>();
        Services.AddScoped<ChartListAddressReader>();
        Services.AddScoped<ShellContext>();
        ComponentFactories.Add(type => !_isLive && type == typeof(LiveChartList), _ => new ThePlaceOfTheLiveOne());
        ComponentFactories.AddStub<ChartDetailsDialog>(given => $"<div data-details data-open=\"{given.Get(d => d.Visible)}\" data-place=\"{given.Get(d => d.OfficialPlace)} {given.Get(d => d.OfficialFolderPlace)}\">{given.Get(d => d.Chart).Song.Name}</div>");
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
    }

    private void SignIn(bool isIn = true) => CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(isIn);

    private static ChartSearchResult A(string song, int level = 20, ChartSearchMyState? best = null, Action<ChartBuilder>? more = null)
    {
        var chart = new ChartBuilder().WithSongName(song).WithArtist("BanYa").WithStepArtist("SUNNY").WithBpm(160, 160).WithMix(MixEnum.Phoenix2).WithOriginalMix(MixEnum.Prime2).WithLevel(level);
        more?.Invoke(chart);
        return new ChartSearchResult(chart.Build(), MixEnum.Prime2, [new ChartBadge("twists", "Twists", BadgeCategory.Twists)], 7.3m, TierListCategory.VeryHard, null, null, 21.4, null, 40, 2, best);
    }

    private static ChartSearchMyState APassOf(int score) => new(score, PhoenixLetterGrade.SPlus, PhoenixPlate.SuperbGame, null, null, false, true, new DateTimeOffset(2026, 7, 10, 0, 0, 0, TimeSpan.Zero));

    private static ChartSearchResult[] Found(int charts = 2) => Enumerable.Range(1, charts).Select(at => A($"Song {at}")).ToArray();

    private static ChartListPage PageOf(GetChartListQuery query, IReadOnlyList<ChartSearchResult> charts, int? count = null) => new(charts, count ?? charts.Count, query.Page ?? 1)
    {
        Filter = query.Filter ?? "", WrittenFilter = query.Filter ?? "", Ids = charts.Select(found => found.Chart.Id).ToArray(), KnownFields = Everything,
        QuickFilters =
        [
            new ChartListQuickFilter(QuickFilterKind.Uprated, query.Filter == "passed = true" ? "passed = true and change = 'Uprated'" : "change = 'Uprated'", false, 302, []) { MixBefore = MixEnum.Phoenix },
            new ChartListQuickFilter(QuickFilterKind.Passed, query.Filter == "passed = true" ? "" : "passed = true", query.Filter == "passed = true", 344, [])
        ]
    };

    private void Finds(params ChartSearchResult[] charts) => _answers = query => Task.FromResult(PageOf(query, charts));

    private void Shows(UiDensity look) => UiSettings.Setup(s => s.GetSetting("Density__Charts", It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync(look.ToString());

    private IRenderedComponent<FirstChartList> First(string query = "")
    {
        SetRendererInfo(new RendererInfo("Static", false));
        _isLive = false;
        _request.Request.QueryString = new QueryString(query);
        return RenderComponent<FirstChartList>(p => p.AddCascadingValue<HttpContext>(_request));
    }

    private IRenderedComponent<LiveChartList> Live(string query = "", Guid opens = default)
    {
        SetRendererInfo(new RendererInfo("Server", true));
        _isLive = true;
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/Charts{query}");
        return RenderComponent<LiveChartList>(p => p.Add(live => live.Opens, opens));
    }

    private static string AddressOf(IRenderedFragment page) => Uri.UnescapeDataString(page.Find("[data-address]").GetAttribute("data-address")!);

    private static IElement Quick(IRenderedFragment page, string words) => page.FindAll(".piu-quick").Single(quick => quick.TextContent.Contains(words, StringComparison.Ordinal));

    private static Task PressAsync(IRenderedFragment page, string words) => Quick(page, words).QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = true });

    private static string[] Songs(IRenderedFragment page) => page.FindAll(".piu-chart .name").Select(name => name.TextContent.Split(',')[0]).ToArray();

    [Theory]
    [InlineData(FeatureState.Live, true)]
    [InlineData(FeatureState.SemiDark, false)]
    [InlineData(FeatureState.Dark, false)]
    [Trait("Verifies", "CHLIST-009")]
    public void TheNewListIsThereForWhomItsOnAndTodaysForEverybodyElse(FeatureState state, bool isNew)
    {
        Toggles.Set(FeatureToggle.EveryMix, state);
        ComponentFactories.AddStub<FirstChartList>("<new></new>");
        ComponentFactories.AddStub<ChartListOfToday>("<today></today>");

        var page = RenderComponent<ChartsPage>();

        Assert.Equal((isNew ? 1 : 0, isNew ? 0 : 1), (page.FindAll("new").Count, page.FindAll("today").Count));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-001")]
    public void TheListSaysHowManyThereAreAndWhereAndEachPageHasItsAddress()
    {
        _answers = query => Task.FromResult(PageOf(query, Found(24), 4940));

        var page = First("?Text=slam&Sort=BPM~back&Page=3");

        Assert.Equal("Charts", page.Find("h1").TextContent);
        Assert.StartsWith("4,940 charts with", string.Join(' ', page.Find(".piu-searchline").TextContent.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries)), StringComparison.Ordinal);
        Assert.Equal("Charts on Phoenix 2", page.Find(".piu-chartlist").GetAttribute("aria-label"));
        Assert.Equal(24, page.FindAll(".piu-chart").Count);
        Assert.Equal(("slam", ChartSearchSort.Bpm, true, 3, 24), (_asked[0].Text, _asked[0].Sort, _asked[0].IsTurnedRound, _asked[0].Page, _asked[0].PageSize));
        Assert.Contains("/Charts?Text=slam&Sort=BPM~back&Page=4", page.FindAll(".piu-pager a").Select(link => Uri.UnescapeDataString(link.GetAttribute("href")!)));
    }

    [Theory]
    [InlineData(UiDensity.Comfortable)]
    [InlineData(UiDensity.Compact)]
    [InlineData(UiDensity.Table)]
    [Trait("Verifies", "CHLIST-009")]
    public void TheLivePageDrawsWhatTheFirstResponseDrewAndAsksNothingAgain(UiDensity look)
    {
        Shows(look);
        Finds(A("Bee", best: APassOf(971_204)), A("Moonlight"));
        var first = First("?Filter=level = 20");
        var drawn = Drawn(first.Find("[data-cl-first]"));

        var live = Live("?Filter=level = 20", Guid.Parse(first.Find("[data-opens]").GetAttribute("data-opens")!));

        Assert.Equal(drawn, Drawn(live.Find("[data-cl-live]")));
        Assert.Equal((1, 1), (_asked.Count, _players.Count));

        static string Drawn(IElement page) => string.Join('\n', page.QuerySelectorAll(".cl-top h1, .piu-searchline, .piu-quick, .piu-chartlist a, .piu-chartlist .piu-value, .piu-chartlist .none").Select(part => $"{part.ClassName} {part.GetAttribute("href")} {part.TextContent.Trim()}"));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-009")]
    public void WhoeverComesLaterThanTheFirstAnswerIsKeptIsAnsweredAnew()
    {
        var page = Live("?Filter=level = 20", Guid.NewGuid());

        Assert.Equal("level = 20", Assert.Single(_asked).Filter);
        Assert.Equal(2, page.FindAll(".piu-chart").Count);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-004")]
    [Trait("Verifies", "CHLIST-007")]
    public async Task APressOnAQuickFilterIsAStepInTheAddressOnTheFirstPage()
    {
        var page = Live("?Text=slam&Page=2");

        await PressAsync(page, "Passed");

        page.WaitForAssertion(() => Assert.Equal("/Charts?Text=slam&Filter=passed = true", AddressOf(page)));
        Assert.EndsWith(" step", page.Find("[data-cl-live]").GetAttribute("data-writes"), StringComparison.Ordinal);
        Assert.True(Quick(page, "Passed").QuerySelector("input")!.HasAttribute("checked"));
        Assert.Equal(("slam", "passed = true", 1), (_asked[^1].Text, _asked[^1].Filter, _asked[^1].Page));
        Assert.Contains("Uprated from Phoenix", Quick(page, "Uprated").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-004")]
    public async Task ASecondPressWaitsForTheAnswerToTheFirstAndBuildsOnIt()
    {
        var page = Live();
        var (answer, charts) = (new TaskCompletionSource<ChartListPage>(), Found());
        _answers = query => query.Filter == "passed = true" ? answer.Task : Task.FromResult(PageOf(query, charts));

        await PressAsync(page, "Passed");
        await PressAsync(page, "Uprated");
        Assert.Equal("true", page.Find("[data-cl-live]").GetAttribute("aria-busy"));
        answer.SetResult(PageOf(_asked[^1], charts));

        page.WaitForAssertion(() => Assert.Equal(("/Charts?Filter=passed = true and change = 'Uprated'", null), (AddressOf(page), page.Find("[data-cl-live]").GetAttribute("aria-busy"))));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-007")]
    public async Task AnAnswerThatsOvertakenIsNeverDrawn()
    {
        var page = Live();
        var late = new TaskCompletionSource<ChartListPage>();
        _answers = query => query.Text == "be" ? late.Task : Task.FromResult(PageOf(query, [A("Bee")]));

        var overtaken = page.InvokeAsync(() => page.Instance.Went("/Charts?Text=be"));
        await page.InvokeAsync(() => page.Instance.Went("/Charts?Text=bee"));
        late.SetResult(PageOf(new GetChartListQuery(MixEnum.Phoenix2, Reader), [A("Beat of The War")]));
        await overtaken;

        Assert.Equal(["Bee"], Songs(page));
        Assert.Equal("/Charts?Text=bee", AddressOf(page));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-007")]
    public async Task BackAndALinkAreReadAndNeverWrittenAgain()
    {
        var page = Live();

        await page.InvokeAsync(() => page.Instance.Went("/Charts?Text=slam&Page=2"));
        Assert.Equal(("slam", 2), (_asked[^1].Text, _asked[^1].Page));
        Assert.EndsWith(" back", page.Find("[data-cl-live]").GetAttribute("data-drawn"), StringComparison.Ordinal);

        await page.InvokeAsync(() => page.Instance.GoTo("/Charts?Text=slam&Page=3"));
        Assert.EndsWith(" page", page.Find("[data-cl-live]").GetAttribute("data-drawn"), StringComparison.Ordinal);

        await page.InvokeAsync(() => page.Instance.GoTo("/Charts?Text=slam&Sort=Name"));
        Assert.EndsWith(" top", page.Find("[data-cl-live]").GetAttribute("data-drawn"), StringComparison.Ordinal);
        Assert.Null(page.Find("[data-cl-live]").GetAttribute("data-writes"));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-008")]
    public void AnOlderAddressSaysHowItsWrittenNow()
    {
        var page = First("?Song=slam&LevelMin=22&LevelMax=22&Type=Single");

        Assert.Equal("/Charts?Text=slam&Filter=level = S22", AddressOf(page));
        Assert.True(page.Find("[data-cl-first]").HasAttribute("data-older"));
        Assert.False(First("?Text=slam").FindAll("[data-cl-first]")[^1].HasAttribute("data-older"));
    }

    [Theory]
    [InlineData(UiDensity.Comfortable, ".piu-chart")]
    [InlineData(UiDensity.Compact, ".piu-tile")]
    [InlineData(UiDensity.Table, ".piu-chartrow")]
    [Trait("Verifies", "CHLIST-005")]
    public void TheLookSomebodyPickedIsTheOneTheyComeBackTo(UiDensity look, string drawnAs)
    {
        Shows(look);

        Assert.Equal(2, First().FindAll(drawnAs).Count);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-005")]
    public void ACardSaysWhereItsFromWhoMadeItItsSkillsAndThePlayersBestInItsGradesColor()
    {
        Finds(A("Good Night", best: APassOf(971_204)), A("Bee", more: chart => chart.WithOriginalMix(MixEnum.Phoenix2).WithSongType(SongType.Remix)));

        var cards = First().FindAll(".piu-chart");

        Assert.Equal(["From Prime 2", "New"], cards.Select(card => card.QuerySelector(".piu-from")!.TextContent));
        Assert.Equal(["BanYa", "Steps by SUNNY", "SUNNY", "BPM 160"], cards[0].QuerySelectorAll(".credits *").Where(credit => credit.Children.Length == 0).Select(credit => credit.TextContent.Trim()));
        Assert.Equal("Twists", cards[0].QuerySelector(".skills")!.TextContent.Trim());
        Assert.Contains("971,204", cards[0].TextContent, StringComparison.Ordinal);
        Assert.StartsWith("--score:", cards[0].QuerySelector(".piu-score")!.GetAttribute("style"), StringComparison.Ordinal);
        Assert.Contains("Not played", cards[1].TextContent, StringComparison.Ordinal);
        Assert.Equal("Remix", cards[1].QuerySelector(".name small")!.TextContent);
        Assert.All(cards, card => Assert.Equal(2, card.QuerySelectorAll("button").Length));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-005")]
    public void WithNobodySignedInNothingIsSaidOfAScore()
    {
        SignIn(false);

        var page = First("?Sort=My grade");

        Assert.All(page.FindAll(".piu-chart"), card => Assert.DoesNotContain("played", card.TextContent, StringComparison.Ordinal));
        Assert.Empty(page.FindAll(".piu-chart button"));
        Assert.Empty(_players);
        Assert.Equal(ChartSearchSort.Level, Assert.Single(_asked).Sort);
        Assert.DoesNotContain(page.FindAll(".cl-shown a"), sort => sort.TextContent.Contains("My", StringComparison.Ordinal) || sort.TextContent.Contains("Yours", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(ChartSearchSort.Level, null)]
    [InlineData(ChartSearchSort.Name, null)]
    [InlineData(ChartSearchSort.ScoringLevel, "Scoring level 21.4")]
    [InlineData(ChartSearchSort.PassDifficulty, "Pass: Very Hard")]
    [InlineData(ChartSearchSort.Popularity, "Recap: 40 players")]
    [InlineData(ChartSearchSort.DebutEra, "XX · v1.00.0")]
    [InlineData(ChartSearchSort.Bpm, "BPM 100 to 440")]
    [InlineData(ChartSearchSort.Nps, "NPS 7.3")]
    [InlineData(ChartSearchSort.Duration, "2:07")]
    [InlineData(ChartSearchSort.MyRecent, "3 days ago")]
    [Trait("Verifies", "CHLIST-006")]
    public void WhatTheListIsSortedByIsPrintedInWords(ChartSearchSort sort, string? words)
    {
        var chart = A("Bee", best: APassOf(971_204), more: chart => chart.WithBpm(100, 440).Lasting(127).WithOriginalMix(MixEnum.XX).WithDebut("1.00.0", new DateOnly(2019, 1, 7)));

        Assert.Equal(words, Notes().Of(sort, chart));
    }

    [Theory]
    [InlineData(ChartSearchSort.ScoringLevel, "Not rated")]
    [InlineData(ChartSearchSort.PassDifficulty, "Not rated")]
    [InlineData(ChartSearchSort.Bpm, "BPM unknown")]
    [InlineData(ChartSearchSort.Nps, "NPS unknown")]
    [InlineData(ChartSearchSort.Duration, "Length unknown")]
    [InlineData(ChartSearchSort.MyRecent, null)]
    [Trait("Verifies", "CHLIST-006")]
    public void WhatNobodyKnowsOfAChartIsSaidToo(ChartSearchSort sort, string? words)
    {
        var chart = A("Bee", more: chart => chart.Lasting(0)) with { ScoringLevel = null, PassDifficulty = null, Nps = null };
        chart = chart with { Chart = chart.Chart with { Song = chart.Chart.Song with { Bpm = null } } };

        Assert.Equal(words, Notes().Of(sort, chart));
    }

    private ListNotes Notes() => new(Services.GetRequiredService<Microsoft.Extensions.Localization.IStringLocalizer<ScoreTracker.Web.App>>(), new DateTimeOffset(2026, 7, 13, 0, 0, 0, TimeSpan.Zero));

    [Fact]
    [Trait("Verifies", "CHLIST-006")]
    public void EverySortIsALinkTheOneInUseTurnsItRoundAndEveryCardSaysIt()
    {
        var page = First("?Text=slam&Sort=NPS&Page=2");

        var sorts = page.FindAll(".cl-shown a");
        Assert.Equal(["Yours first", "Level", "Scoring level", "Pass Difficulty", "Popularity", "Newest content", "Name", "BPM", "NPS", "Duration", "My grade", "My recent"], sorts.Select(sort => sort.QuerySelector(".by")!.TextContent));
        Assert.Equal("NPS", sorts.Single(sort => sort.GetAttribute("aria-checked") == "true").QuerySelector(".by")!.TextContent);
        Assert.Equal("/Charts?Text=slam&Sort=NPS~back", Uri.UnescapeDataString(sorts[8].GetAttribute("href")!));
        Assert.Equal("/Charts?Text=slam", sorts[1].GetAttribute("href"));
        Assert.All(page.FindAll(".piu-chart"), card => Assert.Contains("NPS 7.3", card.TextContent, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("?Sort=Yours first", "Yours first, most mixes", "/Charts?Sort=Yours first~back")]
    [InlineData("?Sort=Yours first~back", "Yours first, fewest mixes", "/Charts?Sort=Yours first")]
    [Trait("Verifies", "CHLIST-006")]
    public void YoursFirstStandsAtTheTopOfTheMenuAndLevelIsStillWhatTheListOpensWith(string query, string says, string pressed)
    {
        var page = First(query);

        Assert.Equal(says, page.Find(".cl-sort .label").TextContent);
        Assert.Equal(pressed, Uri.UnescapeDataString(page.Find(".cl-shown a").GetAttribute("href")!).Replace('+', ' '));
        Assert.Equal((ChartSearchSort.YoursFirst, query.EndsWith("back", StringComparison.Ordinal)), (_asked[0].Sort, _asked[0].IsTurnedRound));
        Assert.Equal("Level, highest first", First().FindAll(".cl-sort .label")[^1].TextContent);
    }

    [Theory]
    [InlineData(UiDensity.Compact, ".piu-value")]
    [InlineData(UiDensity.Table, "[aria-sort=ascending], [aria-sort=descending]")]
    [Trait("Verifies", "CHLIST-006")]
    public void YoursFirstPrintsNothingAndHasNoColumn(UiDensity look, string what)
    {
        Shows(look);

        var page = First("?Sort=Yours first");

        Assert.Empty(page.FindAll(what));
        Assert.DoesNotContain(page.FindAll(".cl-table th"), head => head.TextContent.Contains("Yours", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-010")]
    public void WhereNothingFitsTheThreeConditionsThatBringMostCanBeTakenAway()
    {
        _answers = query => Task.FromResult(new ChartListPage([], 0, 1)
        {
            WrittenFilter = query.Filter!, CountWithoutText = 2,
            Conditions = [Condition("bpm", "180", 4), Condition("nps", "7", 0), Condition("noteCount", "700", 118), Condition("duration", "90", 31)]
        });

        var page = First("?Text=slam&Filter=all four");

        Assert.Equal("No chart on Phoenix 2 fits all of it", page.Find(".cl-none h2").TextContent);
        Assert.Equal(["118", "31", "4"], page.FindAll(".cl-none li small").Select(count => count.TextContent));
        Assert.Equal("/Charts?Text=slam&Filter=without noteCount", Uri.UnescapeDataString(page.Find(".cl-none li a").GetAttribute("href")!));
        Assert.Equal(("Start over", "/Charts"), (page.Find(".cl-none .over").TextContent, page.Find(".cl-none .over").GetAttribute("href")));

        static PqlHelpCondition Condition(string field, string value, int without) => new($"{field} = {value}", new PqlAsks(field, "=", [new PqlAsked(new PqlAskedEnd(value, decimal.Parse(value)))]), $"without {field}", without);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-010")]
    public void ANameNobodyHasIsSaidAsItWasTypedAndNeverDrawnAsHtml()
    {
        Finds();

        var page = First($"?Text={Uri.EscapeDataString("<b id=mine>adios</b>")}");

        Assert.Equal("Nothing is called “<b id=mine>adios</b>” on Phoenix 2", page.Find(".cl-none h2").TextContent);
        Assert.Empty(page.FindAll("#mine, .cl-none li"));
    }

    [Theory]
    [InlineData("", ".cl-none h2")]
    [InlineData("level = S22", ".cl-said p")]
    [Trait("Verifies", "CHLIST-011")]
    public void AFilterThatIsntFinishedIsSaid(string itsFinishedPart, string where)
    {
        _answers = query => Task.FromResult(PageOf(query, itsFinishedPart.Length == 0 ? [] : Found()) with { IsWhole = false, WrittenFilter = itsFinishedPart });

        var page = First("?Filter=level = S22 and pas");

        Assert.Equal("The filter isn’t finished", page.Find(where).TextContent.Trim());
        Assert.Equal("/Charts?Filter=level = S22 and pas", AddressOf(page));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-011")]
    public void WhatsAboutThePlayerLeadsToSigningInAndBack()
    {
        SignIn(false);
        _answers = query => Task.FromResult(PageOf(query, Found()) with { LeftOut = [new LeftOutOfAFilter("passed", "passed = false")] });

        var link = First("?Filter=level = S22 and passed = false").Find(".cl-said a");

        Assert.Equal("passed is about you. Sign in to use it.", link.TextContent.Trim());
        Assert.Equal("passed", link.QuerySelector("code")!.TextContent);
        Assert.StartsWith("/Login?", link.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("passed = false", Uri.UnescapeDataString(Uri.UnescapeDataString(link.GetAttribute("href")!)).Replace('+', ' '), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-012")]
    [Trait("Verifies", "POPULAR-017")]
    public async Task AChartOpensItsDetailsOverTheListAndTheAddressStays()
    {
        var bee = A("Bee");
        Finds(A("Moonlight"), bee);
        var (better, worse) = (A("Slam").Chart, A("Gargoyle").Chart);
        Mediator.Setup(m => m.Send(new GetOfficialPopularityQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>())).ReturnsAsync([Place(better, 3), Place(bee.Chart, 12), Place(worse, 40)]);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([better, worse, bee.Chart]);
        var page = Live("?Text=bee");

        Assert.False(await page.InvokeAsync(() => page.Instance.Open(Guid.NewGuid(), 0)));
        Assert.Empty(page.FindAll("[data-details]"));
        Assert.True(await page.InvokeAsync(() => page.Instance.Open(bee.Chart.Id, 0)));

        Assert.Equal(("Bee", "True", "12 2"), (page.Find("[data-details]").TextContent, page.Find("[data-details]").GetAttribute("data-open"), page.Find("[data-details]").GetAttribute("data-place")));
        Assert.Equal("/Charts?Text=bee", AddressOf(page));
        Assert.All(page.FindAll(".piu-chart a.name"), link => Assert.StartsWith("/Charts/phoenix-2/", link.GetAttribute("href"), StringComparison.Ordinal));

        await page.InvokeAsync(() => page.Instance.Went("/Charts"));
        Assert.Equal("False", page.Find("[data-details]").GetAttribute("data-open"));

        static OfficialPopularityRecord Place(Chart chart, int place) => new(chart.Id, place, null, []);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-012")]
    public async Task ToDoOnACardIsKeptAndItsBorderTurnsAtOnce()
    {
        var (bee, moonlight) = (A("Bee"), A("Moonlight"));
        _passed.Add(moonlight.Chart.Id);
        Finds(bee, moonlight);
        Mediator.Setup(m => m.Send(It.IsAny<SaveChartToListCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest command, CancellationToken _) => _toDo.Add(((SaveChartToListCommand)command).ChartId)).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<RemoveChartFromListCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest command, CancellationToken _) => _toDo.Remove(((RemoveChartFromListCommand)command).ChartId)).Returns(Task.CompletedTask);
        var page = Live();
        Assert.Equal([null, "passed"], States());

        await page.Find(".piu-chart button[aria-pressed]").ClickAsync(new());
        Assert.Equal(["todo", "passed"], States());

        await page.Find(".piu-chart button[aria-pressed]").ClickAsync(new());
        Assert.Equal([null, "passed"], States());

        string?[] States() => page.FindAll(".piu-chart").Select(card => card.GetAttribute("data-state")).ToArray();
    }

    [Fact]
    [Trait("Verifies", "CHLIST-012")]
    public async Task AScoreRecordedOnACardIsOnItAtOnceAndSoIsItsBorder()
    {
        var bee = A("Bee");
        Finds(bee, A("Moonlight"));
        UpdatePhoenixBestAttemptCommand? saved = null;
        Mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest<ScoreSaveResult> command, CancellationToken _) =>
        {
            saved = (UpdatePhoenixBestAttemptCommand)command;
            _passed.Add(saved.ChartId);
            Finds(bee with { My = APassOf(965_000) }, A("Moonlight"));
        }).ReturnsAsync(new ScoreSaveResult());
        var page = Live();

        await page.Find(".piu-chart .foot button").ClickAsync(new());
        Assert.Equal("Bee", page.FindComponent<RecordOnACard>().Find(".piu-dialog h2").TextContent);
        await page.InvokeAsync(() => page.FindComponent<ScoreInPlace>().Instance.OnSave.InvokeAsync(new ScoreEntry(965_000, PhoenixPlate.SuperbGame)));

        Assert.Equal((bee.Chart.Id, MixEnum.Phoenix2, 965_000, PhoenixPlate.SuperbGame, false), (saved!.ChartId, saved.Mix, (int)saved.Score!.Value, saved.Plate, saved.IsBroken));
        Assert.Contains("965,000", page.Find(".piu-chart").TextContent, StringComparison.Ordinal);
        Assert.Equal("passed", page.Find(".piu-chart").GetAttribute("data-state"));
        Assert.False(page.FindComponent<RecordOnACard>().Instance.Open);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-012")]
    public async Task WhileAnImportRunsAScoreIsntTakenAndTheFormSaysWhy()
    {
        Mediator.Setup(m => m.Send(new GetImportInProgressQuery(Reader, MixEnum.Phoenix2), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var page = Live();

        await page.Find(".piu-chart .foot button").ClickAsync(new());
        await page.InvokeAsync(() => page.FindComponent<ScoreInPlace>().Instance.OnSave.InvokeAsync(new ScoreEntry(965_000, PhoenixPlate.SuperbGame)));

        Assert.Contains("An import is running on this mix.", page.FindComponent<RecordOnACard>().Markup, StringComparison.Ordinal);
        Mediator.Verify(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "EXPORT-001")]
    [Trait("Verifies", "EXPORT-004")]
    public async Task TheFileIsAskedForWithTheSearchOfTheListAndTheColumnsSomebodyPicked()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetChartMetricNamesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        UiSettings.Setup(s => s.GetSetting("Charts__Export__Columns", It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync("Song,MyScore");
        var page = Live("?Text=slam&Filter=level = S22&Sort=BPM~back&Page=2");

        await page.Find(".cl-csv button").ClickAsync(new());

        Assert.Equal("/Charts/Export.csv?Text=slam&Filter=level = S22&Sort=BPM~back&Mix=Phoenix2&Columns=Song", File());
        await page.FindAll(".cl-export label").Single(chip => chip.TextContent.Trim() == "Level").QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = true });
        Assert.Equal("/Charts/Export.csv?Text=slam&Filter=level = S22&Sort=BPM~back&Mix=Phoenix2&Columns=Song,Level", File());
        UiSettings.Verify(s => s.SetSetting("Charts__Export__Columns", "Song,MyScore,Level", It.IsAny<CancellationToken>()));

        string File() => Uri.UnescapeDataString(page.Find("a[download]").GetAttribute("href")!);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-014")]
    public void TheWideTableHasTheColumnsItKnowsAndEachHeadIsALink()
    {
        Shows(UiDensity.Table);
        Finds(A("Bee", best: APassOf(971_204)), A("Solfeggietto", more: chart => chart.WithArtist("Unknown")) with { Nps = null });

        var page = First("?Sort=NPS");

        var heads = page.FindAll(".cl-table thead th");
        Assert.Equal(["Level", "Chart", "Step Artist", "From", "Skills", "Pass Difficulty", "Scoring level", "NPS", "BPM", "My score"], heads.Select(head => head.TextContent.Trim()));
        Assert.Equal("descending", heads[7].GetAttribute("aria-sort"));
        Assert.Equal("/Charts?Sort=NPS~back", Uri.UnescapeDataString(heads[7].QuerySelector("a")!.GetAttribute("href")!));
        Assert.Equal("/Charts?Sort=Newest content", Uri.UnescapeDataString(heads[3].QuerySelector("a")!.GetAttribute("href")!).Replace('+', ' '));
        Assert.Null(heads[4].QuerySelector("a"));
        Assert.Equal(["7.3", "–"], page.FindAll(".cl-table tbody tr").Select(row => row.Children[7].TextContent.Trim()));
        Assert.Equal(["BanYa", ""], page.FindAll(".cl-table .cl-song small").Select(artist => artist.TextContent.Trim()));
        Assert.NotEmpty(page.FindAll(".cl-table .piu-plate"));
    }

    [Theory]
    [InlineData("?Sort=Duration", "Duration", "2:00")]
    [InlineData("?Sort=Popularity", "Popularity", "40")]
    [Trait("Verifies", "CHLIST-014")]
    public void WhatNobodyKnowsOnAMixHasNoColumnAndASortWithoutOneBringsItsOwn(string query, string head, string first)
    {
        Shows(UiDensity.Table);
        _answers = asked => Task.FromResult(PageOf(asked, Found()) with { KnownFields = ["bpm"] });

        var page = First(query);

        Assert.Equal(["Level", "Chart", "From", "BPM", head, "My score"], page.FindAll(".cl-table thead th").Select(each => each.TextContent.Trim()));
        Assert.Equal(first, page.Find(".cl-table tbody tr").Children[4].TextContent.Trim());
    }

    private sealed class ThePlaceOfTheLiveOne : ComponentBase
    {
        [Parameter] public Guid Opens { get; set; }

        [Parameter] public Listed Of { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder) => builder.AddMarkupContent(0, $"<i data-opens=\"{Opens}\"></i>");
    }
}
