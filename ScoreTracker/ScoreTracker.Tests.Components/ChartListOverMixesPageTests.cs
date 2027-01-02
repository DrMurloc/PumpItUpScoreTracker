using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.ChartList;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartListOverMixesPageTests : ComponentTestBase
{
    private static readonly Dictionary<MixEnum, int> Counts = new() { [MixEnum.Prex3] = 174, [MixEnum.XX] = 4_009, [MixEnum.Phoenix2] = 4_940 };
    private static readonly Guid PickMe = Guid.NewGuid();

    private readonly DefaultHttpContext _request = new();
    private readonly List<GetChartListQuery> _asked = [];
    private readonly List<GetMixNumbersQuery> _counted = [];
    private readonly List<IReadOnlyCollection<MixEnum>> _theirs = [];
    private readonly HashSet<Guid> _passed = [];
    private readonly HashSet<Guid> _passedSomewhere = [];
    private Func<GetChartListQuery, ChartListPage> _answers = query => PageOf(query, OnThreeMixes());
    private Func<CancellationToken, Task> _whileItCounts = _ => Task.CompletedTask;
    private bool _isLive;

    public ChartListOverMixesPageTests()
    {
        Toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        CurrentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), "PlayerOne", true, null, new Uri("https://piu.test/avatar.png"), null));
        SignIn();
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartListQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<ChartListPage> query, CancellationToken _) =>
        {
            _asked.Add((GetChartListQuery)query);
            return _answers((GetChartListQuery)query);
        });
        Mediator.Setup(m => m.Send(It.IsAny<GetMixNumbersQuery>(), It.IsAny<CancellationToken>())).Returns(async (IRequest<MixNumbers> query, CancellationToken until) =>
        {
            _counted.Add((GetMixNumbersQuery)query);
            await _whileItCounts(until);
            return new MixNumbers(Counts, ((GetMixNumbersQuery)query).UserId == null ? null : new Dictionary<MixEnum, int> { [MixEnum.XX] = 196 });
        });
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayersChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<PlayersCharts> query, CancellationToken _) =>
        {
            _theirs.Add(((GetPlayersChartsQuery)query).Mixes);
            return new PlayersCharts(new HashSet<Guid>(), new HashSet<Guid>(), _passed.ToHashSet(), _passedSomewhere.ToHashSet(), _passed.ToHashSet());
        });
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartMetricNamesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Services.AddMemoryCache();
        Services.AddLogging();
        Services.AddSingleton<OpenedLists>();
        Services.AddScoped<ChartListAddressReader>();
        Services.AddScoped<ShellContext>();
        ComponentFactories.Add(type => !_isLive && type == typeof(LiveChartList), _ => new NotLiveYet());
        ComponentFactories.AddStub<ChartDetailsDialog>(given => $"<div data-details>{given.Get(d => d.Chart).Song.Name} {given.Get(d => d.Mix)} {string.Join(' ', given.Get(d => d.List)!().Select(each => each.Mix))}</div>");
    }

    private void SignIn(bool isIn = true) => CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(isIn);

    private void Shows(UiDensity look) => UiSettings.Setup(s => s.GetSetting("Density__Charts", It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync(look.ToString());

    private static ChartSearchResult A(string song, MixEnum readOn, int level, ChartOnAMix[] life, ChartSearchMyState? best = null, LegacySlot? slot = null, Guid? id = null)
    {
        var chart = new ChartBuilder().WithId(id ?? Guid.NewGuid()).WithSongName(song).WithArtist("BanYa").WithStepArtist("SUNNY").WithBpm(160, 160).WithMix(readOn).WithOriginalMix(life[0].Mix).WithLevel(level);
        return new ChartSearchResult((slot is { } name ? chart.WithSlot(name) : chart).Build(), life[0].Mix, [new ChartBadge("twists", "Twists", BadgeCategory.Twists)], 7.3m, TierListCategory.Hard, null, null, 21.4, null, 40, 2, best) { Life = life, LevelChanges = 1 };
    }

    private static ChartSearchMyState ALetter(XXLetterGrade grade) => new(null, null, null, grade, null, false, true, new DateTimeOffset(2022, 7, 10, 0, 0, 0, TimeSpan.Zero));

    private static ChartSearchResult[] OnThreeMixes() =>
    [
        A("Slam", MixEnum.Phoenix2, 18, [new(MixEnum.Prex3, 9, LegacySlot.Crazy, null), new(MixEnum.XX, 17, null, ALetter(XXLetterGrade.SS)), new(MixEnum.Phoenix2, 18, null, null)]),
        A("PICK ME", MixEnum.XX, 17, [new(MixEnum.Prime2, 16, null, null), new(MixEnum.XX, 17, null, null)], id: PickMe)
    ];

    private static ChartListPage PageOf(GetChartListQuery query, IReadOnlyList<ChartSearchResult> charts, int? count = null) => new(charts, count ?? charts.Count, query.Page ?? 1)
    {
        Filter = query.Filter ?? "", WrittenFilter = query.Filter ?? "", Ids = charts.Select(found => found.Chart.Id).ToArray(), KnownFields = ["stepArtist", "skill", "passDifficulty", "scoringLevel", "nps", "bpm"]
    };

    private IRenderedComponent<FirstChartList> First(string query)
    {
        SetRendererInfo(new RendererInfo("Static", false));
        _isLive = false;
        _request.Request.QueryString = new QueryString(query);
        return RenderComponent<FirstChartList>(p => p.AddCascadingValue<HttpContext>(_request));
    }

    private IRenderedComponent<LiveChartList> Live(string query, Guid opens = default)
    {
        SetRendererInfo(new RendererInfo("Server", true));
        _isLive = true;
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/Charts{query}");
        return RenderComponent<LiveChartList>(p => p.Add(live => live.Opens, opens));
    }

    private static string AddressOf(IRenderedFragment page) => Decoded(page.Find("[data-address]").GetAttribute("data-address"));

    private static string Decoded(string? address) => Uri.UnescapeDataString(address!).Replace('+', ' ');

    private static string Read(IElement element) => string.Join(' ', element.TextContent.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));

    [Theory]
    [Trait("Verifies", "CHLIST-001")]
    [Trait("Verifies", "CHLIST-019")]
    [InlineData("", "Phoenix 2", "charts with", "Charts on Phoenix 2", 1)]
    [InlineData("?Mixes=All", "All Mixes", "charts with", "Charts on All Mixes", 33)]
    [InlineData("?Mixes=xx", "All Mixes", "charts on XX with", "Charts on XX", 1)]
    [InlineData("?Mixes=phoenix-2", "All Mixes", "charts on Phoenix 2 with", "Charts on Phoenix 2", 1)]
    [InlineData("?Mixes=nx-new-xenesis..fiesta-2", "All Mixes", "charts on NX to Fiesta 2 with", "Charts on NX to Fiesta 2", 6)]
    [InlineData("?Mixes=fiesta,xx,rise", "All Mixes", "charts on 3 mixes with", "Charts on 3 mixes", 3)]
    public void TwoButtonsSayWhichMixesAndTheListNamesThemToo(string query, string lit, string counted, string named, int mixes)
    {
        var page = First(query);

        Assert.Equal(["Phoenix 2", "All Mixes"], page.FindAll(".cl-where button").Select(button => button.TextContent));
        Assert.All(page.FindAll(".mx-which"), group => Assert.Equal(lit, group.QuerySelector("[aria-pressed=true]")!.TextContent));
        Assert.Equal(2, page.FindAll(".mx-which").Count);
        Assert.StartsWith($"2 {counted}", Read(page.Find(".piu-searchline .count")), StringComparison.Ordinal);
        Assert.Equal(named, page.Find(".piu-chartlist").GetAttribute("aria-label"));
        Assert.Equal((mixes, query.Length == 0 ? 0 : 1, query.Length == 0 ? 0 : 1), (Assert.Single(_asked).Mixes.Count, _counted.Count, page.FindAll(".piu-mixbar").Count));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-009")]
    [Trait("Verifies", "CHLIST-019")]
    public void TheFirstAnswerHasTheNumbersOfTheBarAndTheLivePageAsksNothingAgain()
    {
        var first = First("?Mixes=All");
        Assert.Equal("4,009", first.Find(".stop[data-stop=XX] .n").TextContent);

        var live = Live("?Mixes=All", Guid.Parse(first.Find("[data-opens]").GetAttribute("data-opens")!));

        Assert.Equal("4,009", live.Find(".stop[data-stop=XX] .n").TextContent);
        Assert.Equal((1, 1, 1), (_asked.Count, _counted.Count, _theirs.Count));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-022")]
    public void WhoeverReloadsBeforeTheListWasThereGetsItWithTheQuickFilterCarriedOver()
    {
        _answers = query => PageOf(query, OnThreeMixes()) with { Filter = query.FilterIsFrom == null ? query.Filter ?? "" : "passedOn = none" };

        var page = First("?Mixes=All&Filter=passed = false&FilterFrom=phoenix-2");

        Assert.Equal(("passed = false", MixEnum.Phoenix2), (Assert.Single(_asked).Filter, Assert.Single(_asked[0].FilterIsFrom!)));
        Assert.Equal(("/Charts?Mixes=All&Filter=passedOn = none", ""), (AddressOf(page), page.Find("[data-cl-first]").GetAttribute("data-older")));
        Assert.Equal("passedOn = none", Assert.Single(_counted).Filter);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-019")]
    public void TheFirstAnswerDoesntWaitForNumbersThatTakeLong()
    {
        _whileItCounts = until => Task.Delay(Timeout.Infinite, until);

        var page = First("?Mixes=xx");

        page.WaitForAssertion(() => Assert.Equal((2, "true"), (page.FindAll(".piu-chart").Count, page.Find(".piu-mixbar").GetAttribute("aria-busy"))), TimeSpan.FromSeconds(30));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-020")]
    [Trait("Verifies", "CHLIST-021")]
    public void ACardOverSeveralMixesDrawsItsLifeNamesAnotherMixAndHasTheNewestScoreFromElsewhereBeside()
    {
        var charts = OnThreeMixes();
        _passedSomewhere.Add(charts[0].Chart.Id);
        _answers = query => PageOf(query, charts);

        var page = First("?Mixes=All");
        var (slam, pickMe) = (page.FindAll(".piu-chart")[0], page.FindAll(".piu-chart")[1]);

        Assert.Equal("/Songs/slam", slam.QuerySelector(".piu-trail")!.GetAttribute("href"));
        Assert.Equal("Slam: First on Prex 3 as Crazy 9. 17 on XX, 18 on Phoenix 2. Missing on Exceed, Exceed 2, Zero, NX, NX2, NXA, Fiesta, Fiesta EX, Fiesta 2, Prime, Prime 2 and Phoenix. Your best: SS on XX. Open the song", slam.QuerySelector(".piu-trail .piu-hide")!.TextContent);
        Assert.Equal((null, "XX"), (slam.QuerySelector(".of")?.TextContent, pickMe.QuerySelector(".of")?.TextContent));
        Assert.Equal(("Not played", "XX"), (slam.QuerySelector(".line .none")!.TextContent, slam.QuerySelector(".elsewhere small")!.TextContent));
        Assert.Null(pickMe.QuerySelector(".elsewhere"));
        Assert.Equal(("elsewhere", null), (slam.GetAttribute("data-state"), pickMe.GetAttribute("data-state")));
        Assert.All([slam, pickMe], card => Assert.Equal(["BanYa", "SUNNY", "BPM 160"], card.QuerySelectorAll(".credits [translate=no], .credits .bpm").Select(credit => credit.TextContent.Trim())));
        Assert.Empty(page.FindAll(".piu-from, .skills"));
        Assert.Equal(["Record a score on Phoenix 2", "Record a score on XX"], page.FindAll(".piu-chart .acts button[aria-label^=Record]").Select(button => button.GetAttribute("aria-label")));
        Assert.Equal(33, Assert.Single(_theirs).Count);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-020")]
    public void OnOneOtherMixACardSaysWhereItsFromAsOnYours()
    {
        _answers = query => PageOf(query, [A("PICK ME", MixEnum.XX, 17, [new(MixEnum.Prime2, 16, null, null)]) with { Life = [] }]);

        var page = First("?Mixes=xx");

        Assert.Equal("From Prime 2", page.Find(".piu-chart .piu-from").TextContent);
        Assert.Empty(page.FindAll(".piu-chart :is(.piu-trail, .of)"));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-023")]
    public async Task YouIsAStepPutsYoursFirstAndStaysOutOfAVisitorsAddress()
    {
        var page = Live("?Mixes=All&Page=2");

        await page.Find(".piu-mixbar").TriggerEventAsync("onmixeslooked", new MixesLookedEventArgs { Number = 1, To = $"You {string.Join(' ', ChartListMixes.All)}", IsResting = false });

        page.WaitForAssertion(() => Assert.Equal("/Charts?Mixes=All&You=1", AddressOf(page)));
        Assert.Equal((ChartSearchSort.YoursFirst, 1, "Yours first, most mixes"), (_asked[^1].Sort, _asked[^1].Page, page.Find(".cl-sort .label").TextContent));
        Assert.EndsWith(" step", page.Find("[data-cl-live]").GetAttribute("data-writes"), StringComparison.Ordinal);
        Assert.Equal(("true", "196"), (page.Find(".you").GetAttribute("aria-pressed"), page.Find(".stop[data-stop=XX] .p").TextContent));

        SignIn(false);
        var visitors = First("?Mixes=All&You=1");
        Assert.Equal(("/Charts?Mixes=All", 0, ChartSearchSort.MixesItStoodOn), (AddressOf(visitors), visitors.FindAll("[data-cl-first] .you").Count, _asked[^1].Sort));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-023")]
    [InlineData("?Mixes=All&Sort=BPM&Page=2", "/Charts?Mixes=All&You=1&Sort=BPM&Page=2", "stay")]
    [InlineData("?Mixes=All&Sort=Yours first", "/Charts?Mixes=All&You=1", "stay")]
    [InlineData("?Mixes=All", "/Charts?Mixes=All&You=1", "top")]
    public async Task ASortSomebodyPickedStaysWithYouAndTheListWhereItIs(string query, string address, string goes)
    {
        var page = Live(query);

        await page.InvokeAsync(() => page.FindComponent<ChartListView>().Instance.OnYou.InvokeAsync(true));

        Assert.Equal(address, AddressOf(page));
        Assert.EndsWith($" {goes}", page.Find("[data-cl-live]").GetAttribute("data-drawn"), StringComparison.Ordinal);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-006")]
    [Trait("Verifies", "CHLIST-024")]
    [InlineData("?Mixes=All", "Mixes it stood on, most first", "")]
    [InlineData("?Mixes=prime,xx", "Level, highest first", "")]
    [InlineData("?Mixes=prime,xx&Sort=Mixes it stood on", "Mixes it stood on, most first", "3 mixes")]
    [InlineData("?Mixes=All&Sort=Level changes~back", "Level changes, fewest first", "1 change")]
    public void OverSeveralMixesThereAreTwoSortsMoreAndWhatSomebodyPickedIsPrinted(string query, string label, string printed)
    {
        var page = First(query);

        Assert.Equal(["Mixes it stood on", "Level changes"], page.FindAll(".cl-shown .by").TakeLast(2).Select(sort => sort.TextContent));
        Assert.Equal(label, page.Find(".cl-sort .label").TextContent);
        Assert.Equal(printed, page.Find(".piu-chart").QuerySelector(".note")?.TextContent ?? "");
    }

    [Theory]
    [Trait("Verifies", "CHLIST-024")]
    [InlineData(1, 30, 6, 24, 0)]
    [InlineData(2, 30, 5, 1, 5)]
    [InlineData(1, 3, 1, 2, 1)]
    [InlineData(2, 48, 30, 0, 24)]
    [InlineData(1, 3, 0, 3, 0)]
    public void ChartsFromBeforeExceedStandUnderAHeadingOfTheirOwnOnWhicheverPageTheyAre(int number, int count, int before, int now, int then)
    {
        _answers = query => PageOf(query, Enumerable.Range(0, now + then).Select(at => at < now
            ? A($"Now {at}", MixEnum.Zero, 12, [new(MixEnum.Zero, 12, null, null)])
            : A($"Then {at}", MixEnum.Prex3, 9, [new(MixEnum.Prex3, 9, LegacySlot.Crazy, null)], slot: LegacySlot.Crazy)).ToArray(), count) with { Number = number, CountBeforeExceed = before };

        foreach (var look in Enum.GetValues<UiDensity>())
        {
            Shows(look);
            var page = First($"?Mixes=the-premiere-3..zero&Page={number}");

            var parts = page.FindAll("[data-cl-first] .piu-chartlist").Select(list => list.QuerySelectorAll(".piu-chart .name, .piu-tile, .piu-chartrow .name").Length).ToArray();
            Assert.Equal(new[] { now, then }.Where(part => part > 0), parts);
            Assert.Equal(then > 0 ? ["Before Exceed"] : Array.Empty<string>(), page.FindAll(".cl-before h2").Select(head => head.TextContent));
            Assert.Equal(then, page.FindAll(".cl-before :is(.piu-chart .name, .piu-tile, .piu-chartrow .name)").Count);
            page.Dispose();
        }
    }

    [Fact]
    [Trait("Verifies", "CHLIST-014")]
    public void TheWideTableHasTheLineInPlaceOfWhereAChartIsFromAndNamesAnotherMixUnderItsLevel()
    {
        Shows(UiDensity.Table);

        var page = First("?Mixes=All");

        var heads = page.FindAll(".cl-table thead th");
        Assert.Equal(["Level", "Chart", "Step Artist", "Through the mixes", "Skills", "Pass Difficulty", "Scoring level", "NPS", "BPM", "My score"], heads.Select(head => head.TextContent.Trim()));
        Assert.Equal(("descending", "/Charts?Mixes=All&Sort=Mixes it stood on~back"), (heads[3].GetAttribute("aria-sort"), Decoded(heads[3].QuerySelector("a")!.GetAttribute("href"))));
        var rows = page.FindAll(".cl-table tbody tr");
        Assert.Equal([null, "XX"], rows.Select(row => row.QuerySelector(".cl-on")?.TextContent));
        Assert.Equal(("XX", "Not played"), (rows[0].QuerySelector(".cl-other small")!.TextContent, rows[1].Children[^1].TextContent.Trim()));
        Assert.Equal(2, page.FindAll(".cl-table .piu-trail").Count);
        Assert.Contains("Newest content", First("?Mixes=All&Sort=Newest content").FindAll(".cl-table thead th").Select(head => head.TextContent.Trim()));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-012")]
    [Trait("Verifies", "DETAILS-002")]
    public async Task DetailsOpenOnTheMixAChartIsReadOnAndGoOnThroughTheList()
    {
        var page = Live("?Mixes=All");

        Assert.True(await page.InvokeAsync(() => page.Instance.Open(PickMe, 0)));

        Assert.Equal("PICK ME XX Phoenix2 XX", page.Find("[data-details]").TextContent);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-020")]
    [Trait("Verifies", "RECORD-001")]
    [Trait("Verifies", "RECORD-008")]
    public async Task RecordAsksForALetterOnAnOldMixNamesItAndSavesThere()
    {
        UpdateXXBestAttemptCommand? saved = null;
        Mediator.Setup(m => m.Send(It.IsAny<UpdateXXBestAttemptCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest command, CancellationToken _) =>
        {
            saved = (UpdateXXBestAttemptCommand)command;
            _answers = query => PageOf(query, [A("PICK ME", MixEnum.XX, 17, [new(MixEnum.XX, 17, null, ALetter(XXLetterGrade.SS))], ALetter(XXLetterGrade.SS), id: PickMe)]);
            _passed.Add(PickMe);
        }).Returns(Task.CompletedTask);
        var page = Live("?Mixes=All");

        await page.Find(".piu-chart .acts button[aria-label='Record a score on XX']").ClickAsync(new());
        var form = page.FindComponent<RecordOnACard>();
        Assert.Contains("XX", Read(form.Find(".piu-dialog .head")), StringComparison.Ordinal);
        Assert.Contains("--jacket:4rem", form.Find(".piu-jacket").GetAttribute("style"), StringComparison.Ordinal);
        Assert.Equal(MixEnum.XX, form.FindComponent<ScoreInPlace>().Instance.Mix);
        await page.InvokeAsync(() => form.FindComponent<ScoreInPlace>().Instance.OnSave.InvokeAsync(new ScoreEntry(XXLetterGrade.SS)));

        Assert.Equal((PickMe, MixEnum.XX, XXLetterGrade.SS, false), (saved!.chartId, saved.Mix, saved.LetterGrade, saved.IsBroken));
        Assert.Equal(("passed", false), (page.Find(".piu-chart").GetAttribute("data-state"), form.Instance.Open));
        Assert.Equal(2, _counted.Count);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-010")]
    [InlineData("?Text=adios", "Nothing is called “adios” on Phoenix 2", "22 on other mixes", 2, "/Charts")]
    [InlineData("?Mixes=xx&Text=adios", "Nothing is called “adios” on XX", "22 on other mixes", 2, "/Charts?Mixes=xx")]
    [InlineData("?Mixes=prime,xx&Text=adios&You=1", "Nothing is called “adios” on these mixes", "22 on other mixes", 0, "/Charts?Mixes=prime,xx&You=1")]
    [InlineData("?Mixes=All&Text=adios", "Nothing is called “adios” on any mix", null, 0, "/Charts?Mixes=All")]
    public void WhatOtherMixesHaveIsOneButtonAwayAndAFewSongsStandThere(string query, string says, string? button, int songs, string anew)
    {
        ChartOnAMix[] early = [new(MixEnum.NxAbsolute, 14, null, null), new(MixEnum.Fiesta2, 14, null, null)], late = [new(MixEnum.XX, 17, null, null)];
        _answers = asked => asked.Mixes.Count < 33 || query.Contains("All", StringComparison.Ordinal) ? PageOf(asked, [])
            : PageOf(asked, [A("Adios", MixEnum.Fiesta2, 14, early), A("Adios", MixEnum.Fiesta2, 3, early), .. new[] { A("Adios", MixEnum.XX, 17, late) }.Select(chart => chart with { Chart = chart.Chart with { Song = chart.Chart.Song with { Artist = "Everglow" } } })], 22) with { Filter = "carried" };

        var page = Live(query);

        Assert.Equal(says, page.Find(".cl-none h2").TextContent);
        page.WaitForAssertion(() => Assert.Equal(button, page.FindAll(".cl-none .piu-btn").Select(each => each.TextContent.Trim()).SingleOrDefault()));
        Assert.Equal(anew, Decoded(page.Find(".cl-none .over").GetAttribute("href")));
        Assert.Empty(page.FindAll(".cl-elsewhere li"));
        if (button == null) return;
        Assert.Equal(query.Contains("You", StringComparison.Ordinal) ? "/Charts?Mixes=All&Text=adios&You=1" : "/Charts?Mixes=All&Text=adios", Decoded(page.Find(".cl-none .piu-btn").GetAttribute("href")));

        _answers = asked => asked.Mixes.Count < 33 ? PageOf(asked, []) : PageOf(asked, [A("Adios", MixEnum.Fiesta2, 14, early), A("Adios", MixEnum.Fiesta2, 3, early), A("Adios - FULL SONG -", MixEnum.XX, 17, late)]);
        var again = Live(query);
        again.WaitForAssertion(() => Assert.Equal(songs, again.FindAll(".cl-elsewhere li").Count));
        if (songs > 0) Assert.Equal(["Adios BanYaNXA to Fiesta 2", "Adios - FULL SONG - BanYaXX"], again.FindAll(".cl-elsewhere li").Select(song => $"{song.QuerySelector("b")!.TextContent} {song.QuerySelector("small")!.TextContent.Trim()}"));
    }

    [Theory]
    [Trait("Verifies", "EXPORT-001")]
    [Trait("Verifies", "EXPORT-002")]
    [InlineData("?Mixes=All&Filter=passedOn = none&You=1", "charts_all-mixes.csv", true, true, "/Charts/Export.csv?Mixes=All&Filter=passedOn = none&You=1&Mix=Phoenix2&Columns=")]
    [InlineData("?Mixes=prime-2,xx", "charts_prime-2_to_xx.csv", false, true, "/Charts/Export.csv?Mixes=prime-2,xx&Mix=Phoenix2&Columns=")]
    [InlineData("", "charts_phoenix-2.csv", true, false, "/Charts/Export.csv?Mix=Phoenix2&Columns=")]
    public async Task TheFileIsForTheMixesLookedAtWithTheColumnsOneOfThemCarries(string query, string file, bool hasScores, bool hasLetters, string address)
    {
        var page = Live(query);

        await page.Find(".cl-csv button").ClickAsync(new());

        var columns = page.FindAll(".cl-export label").Select(Read).ToArray();
        Assert.Equal((hasScores, hasLetters), (columns.Contains(ChartsExportDialog.ColumnLabel("MyPhoenixScore")), columns.Contains(ChartsExportDialog.ColumnLabel("MyLegacyGrade"))));
        Assert.StartsWith(file, page.FindAll(".cl-export > p")[^1].TextContent, StringComparison.Ordinal);
        Assert.StartsWith(address, Decoded(page.Find("a[download]").GetAttribute("href")), StringComparison.Ordinal);
    }

    private sealed class NotLiveYet : ComponentBase
    {
        [Parameter] public Guid Opens { get; set; }

        [Parameter] public Listed Of { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder) => builder.AddMarkupContent(0, $"<i data-opens=\"{Opens}\"></i>");
    }
}
