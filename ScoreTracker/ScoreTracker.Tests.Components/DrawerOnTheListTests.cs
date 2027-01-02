using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.ChartDetails;
using ScoreTracker.Web.Components.ChartList;
using ScoreTracker.Web.Services;
using Xunit;
using Page = Bunit.IRenderedComponent<ScoreTracker.Web.Components.ChartList.LiveChartList>;

namespace ScoreTracker.Tests.Components;

public sealed class DrawerOnTheListTests : ComponentTestBase
{
    private readonly AMixToFilter _charts = new AMixToFilter()
        .With("Slam S21", skills: ["Twists"], best: AMixToFilter.Pass("AA", 950_000))
        .With("Slam S22", skills: ["Twists"])
        .With("Bee S22", chart => chart.WithSongType(SongType.Remix), ["Runs"])
        .With("Bee D24", chart => chart.WithSongType(SongType.Remix).WithBpm(200, 200), ["Drills"]);

    private readonly List<GetChartListQuery> _listed = [];
    private readonly List<GetFilterOptionsQuery> _offered = [];

    public DrawerOnTheListTests()
    {
        Toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        CurrentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), "PlayerOne", true, null, new Uri("https://piu.test/avatar.png"), null));
        SignIn();
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        _charts.Answers(Mediator);
        Mediator.Setup(m => m.Send(It.IsAny<GetFilterOptionsQuery>(), It.IsAny<CancellationToken>())).Returns((IRequest<FilterAsOptions> asked, CancellationToken _) =>
        {
            _offered.Add((GetFilterOptionsQuery)asked);
            return OfferAsync((GetFilterOptionsQuery)asked);
        });
        Mediator.Setup(m => m.Send(It.IsAny<GetChartListQuery>(), It.IsAny<CancellationToken>())).Returns((IRequest<ChartListPage> asked, CancellationToken _) => ListAsync((GetChartListQuery)asked));
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayersChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new PlayersCharts(new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>()));
        Services.AddMemoryCache();
        Services.AddSingleton<OpenedLists>();
        Services.AddScoped<ChartListAddressReader>();
        ComponentFactories.AddStub<ChartDetailsDialog>();
        this.RenderInteractive();
    }

    private static readonly TimeSpan LongerThanItEverTakes = TimeSpan.FromSeconds(30);

    private readonly List<TaskCompletionSource> _heldLists = [];
    private readonly List<TaskCompletionSource> _heldOffers = [];
    private bool _holdsLists;
    private bool _holdsOffers;

    private static Task Held(List<TaskCompletionSource> held, bool holds)
    {
        if (!holds) return Task.CompletedTask;
        held.Add(new TaskCompletionSource());
        return held[^1].Task;
    }

    private async Task<FilterAsOptions> OfferAsync(GetFilterOptionsQuery asked)
    {
        await Held(_heldOffers, _holdsOffers);
        return _charts.Options("", how: _ => asked);
    }

    private async Task LetGoAsync(Page page, List<TaskCompletionSource> held, bool newestFirst = true)
    {
        (_holdsLists, _holdsOffers) = (false, false);
        var all = newestFirst ? held.AsEnumerable().Reverse().ToArray() : held.ToArray();
        held.Clear();
        foreach (var each in all) await page.InvokeAsync(each.SetResult);
    }

    private static Task Within(Func<Task> all) => Task.Run(all).WaitAsync(LongerThanItEverTakes);

    private Func<GetChartListQuery, Task> Meanwhile { get; set; } = _ => Task.CompletedTask;

    private void SignIn(bool isIn = true) => CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(isIn);

    private async Task<ChartListPage> ListAsync(GetChartListQuery asked)
    {
        _listed.Add(asked);
        await Meanwhile(asked);
        await Held(_heldLists, _holdsLists);
        var options = _charts.Options("", how: _ => new GetFilterOptionsQuery(MixEnum.Phoenix2, asked.UserId, asked.Filter ?? "") { Open = [] });
        var quick = options.Conditions.Any(condition => condition.Text == "passed = false");
        return new ChartListPage([new ChartSearchResult(new ChartBuilder().WithSongName($"Found {asked.Text} {asked.Filter}").WithMix(MixEnum.Phoenix2).Build(), MixEnum.Phoenix2, [], null, null, null, null, null, null, 0, 0, null)], options.Count, asked.Page ?? 1)
        {
            Filter = asked.Filter ?? "", WrittenFilter = options.IsWhole ? options.Filter : string.Join(" and ", options.Conditions.Select(condition => condition.Text)), IsWhole = options.IsWhole,
            Conditions = options.Conditions.Select(condition => condition with { IsAQuickFilter = condition.Text == "passed = false" }).ToArray(),
            LeftOut = asked.UserId == null && asked.Filter?.Contains("passed", StringComparison.Ordinal) == true ? [new LeftOutOfAFilter("passed", "passed = false")] : [],
            QuickFilters = [new ChartListQuickFilter(QuickFilterKind.NotPassed, string.IsNullOrEmpty(asked.Filter) ? "passed = false" : $"{asked.Filter} and passed = false", quick, 3, [])]
        };
    }

    private Page Open(string query)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/Charts{query}");
        return RenderComponent<LiveChartList>();
    }

    private static Task TurnAsync(Page page, bool isOpen) => page.Find("dialog#filters").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = "filters", Open = isOpen });

    private static Task PressAsync(Page page, string words)
    {
        var box = page.FindAll(".fd-options .piu-chip").First(chip => chip.TextContent.StartsWith(words, StringComparison.Ordinal)).QuerySelector("input")!;
        return box.ChangeAsync(new ChangeEventArgs { Value = !box.HasAttribute("data-on") });
    }

    private static string? Written(Page page) => page.Find("[data-cl-live]").GetAttribute("data-writes");

    private static string AddressOf(Page page) => Uri.UnescapeDataString(page.Find("[data-cl-live]").GetAttribute("data-address")!);

    private static string[] Pieces(Page page) => page.FindAll(".cl-said .piece:not([data-look]) > button:first-child").Select(piece => piece.TextContent.Trim()).ToArray();

    private static string Counted(Page page) => page.Find(".cl-filters .piu-btn").TextContent.Trim();

    private static string Foot(Page page) => page.Find("#filters .foot > [data-kind=primary]").TextContent.Trim();

    private static string Head(Page page) => page.Find(".piu-searchline > .count > b").TextContent;

    private void ExpectTheSameQuestion() => Assert.Equal((_offered[^1].Mixes.Single(), _offered[^1].UserId, _offered[^1].PlainSearch), (_listed[^1].Mixes.Single(), _listed[^1].UserId, _listed[^1].Text));

    [Fact]
    [Trait("Verifies", "CHLIST-018")]
    public async Task WhatsOnStandsOverTheListAndEachCrossTakesOutItsOwn()
    {
        var page = Open("?Text=slam&Filter=level = S22 and skill = 'Twists' and passed = false");

        Assert.Equal(["S22", "With Twists"], Pieces(page));
        Assert.Equal("Filters3", Counted(page));
        Assert.Equal("Filters3", page.Find(".piu-dock .piu-btn").TextContent.Trim());

        await page.FindAll(".cl-said .out")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal("/Charts?Text=slam&Filter=level = S22 and passed = false", AddressOf(page));
        Assert.EndsWith(" step", Written(page), StringComparison.Ordinal);
        Assert.Equal(["S22"], Pieces(page));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-018")]
    public async Task ClearTakesTheWholeFilterAndLeavesTheSearch()
    {
        var page = Open("?Text=slam&Filter=level = S22 and skill = 'Twists' and passed = false&Sort=Name");

        await page.Find(".cl-said .clear").ClickAsync(new MouseEventArgs());

        Assert.Equal("/Charts?Text=slam&Sort=Name", AddressOf(page));
        Assert.Empty(page.FindAll(".cl-said"));
        Assert.Equal("Filters", Counted(page));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-018")]
    public void WhatIsLeftOutForWantOfASignInIsntSaidNorCounted()
    {
        SignIn(false);

        var page = Open("?Filter=level = S22 and passed = false");

        Assert.Equal(["S22"], Pieces(page));
        Assert.Equal("Filters1", Counted(page));
        Assert.Equal("passed is about you. Sign in to use it.", page.Find(".cl-said a").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-015")]
    public async Task TheListFollowsEachPressAndTheAddressIsWrittenOnceWhenTheDrawerIsShut()
    {
        var page = Open("?Text=slam&Page=2");
        await TurnAsync(page, isOpen: true);

        await PressAsync(page, "Remix");
        page.WaitForAssertion(() => Assert.Equal("songType = 'Remix'", _listed[^1].Filter));
        await PressAsync(page, "Runs");
        page.WaitForAssertion(() => Assert.Equal(("songType = 'Remix' and skill = 'Runs'", 1), (_listed[^1].Filter, _listed[^1].Page)));

        ExpectTheSameQuestion();
        Assert.Equal(("1", "Show 1 chart"), (Head(page), Foot(page)));
        Assert.Equal((null, "/Charts?Text=slam&Page=2"), (Written(page), AddressOf(page)));

        await TurnAsync(page, isOpen: false);

        Assert.EndsWith(" step", Written(page), StringComparison.Ordinal);
        Assert.Equal("/Charts?Text=slam&Filter=songType = 'Remix' and skill = 'Runs'", AddressOf(page));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public async Task WhatIsTakenBackInTheDrawerLeavesTheListOnItsPageAndNoStep()
    {
        var page = Open("?Filter=level = S22&Page=2");
        await TurnAsync(page, isOpen: true);

        await PressAsync(page, "Remix");
        page.WaitForAssertion(() => Assert.Equal(1, _listed[^1].Page));
        await PressAsync(page, "Remix");
        page.WaitForAssertion(() => Assert.Equal(("level = S22", 2), (_listed[^1].Filter, _listed[^1].Page)));
        await TurnAsync(page, isOpen: false);

        Assert.Equal((null, "/Charts?Filter=level = S22&Page=2"), (Written(page), AddressOf(page)));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public async Task AnAnswerToAnEarlierPressIsNeverDrawnInTheList()
    {
        var late = new TaskCompletionSource();
        var page = Open("");
        await TurnAsync(page, isOpen: true);
        Meanwhile = asked => asked.Filter == "songType = 'Remix'" ? late.Task : Task.CompletedTask;

        await PressAsync(page, "Remix");
        page.WaitForAssertion(() => Assert.Equal("true", page.Find("[data-cl-live]").GetAttribute("aria-busy")));
        await PressAsync(page, "Drills");
        page.WaitForAssertion(() => Assert.Null(page.Find("[data-cl-live]").GetAttribute("aria-busy")));
        late.SetResult();
        await page.InvokeAsync(() => { });

        Assert.Equal(("1", "Show 1 chart"), (Head(page), Foot(page)));
        Assert.Contains("songType = 'Remix' and skill = 'Drills'", page.Find(".piu-chart .name").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    [Trait("Verifies", "CHLIST-017")]
    public async Task ASearchAndAQuickFilterThatArriveWhileTheDrawerIsOpenCountInItToo()
    {
        var page = Open("");
        await TurnAsync(page, isOpen: true);

        await page.Find(".piu-searchline input").ChangeAsync(new ChangeEventArgs { Value = "slam" });
        page.WaitForAssertion(() => Assert.Equal("slam", _offered[^1].PlainSearch));
        await page.Find(".piu-quick input").ChangeAsync(new ChangeEventArgs { Value = true });
        page.WaitForAssertion(() => Assert.Equal("passed = false", _offered[^1].Filter));
        ExpectTheSameQuestion();
        await PressAsync(page, "Remix");

        page.WaitForAssertion(() => Assert.Equal("passed = false and songType = 'Remix'", _listed[^1].Filter));
        ExpectTheSameQuestion();
    }

    [Theory]
    [Trait("Verifies", "CHLIST-011")]
    [InlineData("level = S22 and pas", ".cl-said p > button", "The filter isn’t finished", 1)]
    [InlineData("level =", ".cl-none > .piu-btn", "Finish it in PQL", 1)]
    public async Task AFilterThatIsntFinishedLeadsToWhereItsWritten(string filter, string by, string says, int on)
    {
        var page = Open($"?Filter={filter}");

        Assert.Equal((says, $"Filters{on}"), (page.Find(by).TextContent.Trim(), Counted(page)));
        Assert.Empty(Pieces(page));
        await page.Find(by).ClickAsync(new MouseEventArgs());
        await TurnAsync(page, isOpen: true);

        Assert.Equal(filter, page.Find(".fd-pql .piu-filterfield").GetAttribute("data-stands"));
        Assert.Null(Written(page));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public async Task ADrawerThatOpensAgainShowsNothingOfAnEarlierFilter()
    {
        var page = Open("?Filter=songType = 'Remix'");
        await TurnAsync(page, isOpen: true);
        Assert.NotEmpty(page.FindAll(".fd-options .piu-chip"));
        await TurnAsync(page, isOpen: false);

        await page.Find(".cl-said .out").ClickAsync(new MouseEventArgs());

        Assert.Empty(page.FindAll(".fd-options"));
        await TurnAsync(page, isOpen: true);
        Assert.Equal("", _offered[^1].Filter);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-018")]
    [InlineData("bpm >= 180 and bpm >= 180", 2)]
    [InlineData("skill = 'Twists' and skill = 'Twists' and passedOn = 'XX' and passedOn = 'XX'", 4)]
    [InlineData("level = S22 and level = S22 and onMix = 'XX' and onMix = 'XX' and savedIn in ('To Do', 'To Do')", 5)]
    [InlineData("artist = 'MAX' and artist = 'MAX' and version = '1.00.0' and version = '1.00.0' and debutMix = 'XX' and debutMix = 'XX'", 6)]
    public async Task AFilterThatAsksTheSameThingTwiceIsDrawnOnThePageAndOnBothSidesOfTheDrawer(string filter, int conditions)
    {
        var page = Open($"?Filter={filter}");
        Assert.Equal($"Filters{conditions}", Counted(page));

        await TurnAsync(page, isOpen: true);
        foreach (var part in new[] { "OtherMixes", "GradePlateAndLists", "HowHard", "SpeedAndLength", "ThroughTheMixes" })
            await page.Find($"details[data-field={part}]").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = part, Open = true });
        Assert.Empty(page.FindAll(".fd-options [aria-busy]"));
        await PressAsync(page, "Remix");
        page.WaitForAssertion(() => Assert.Equal($"{filter} and songType = 'Remix'", _listed[^1].Filter));
        await page.FindAll("#filters .head .piu-seg input")[1].ChangeAsync(new ChangeEventArgs { Value = "PQL" });
        Assert.Equal($"{filter} and songType = 'Remix'", page.Find(".fd-pql .piu-filterfield").GetAttribute("data-stands"));
        await TurnAsync(page, isOpen: false);

        await page.FindAll(".cl-said .out")[0].ClickAsync(new MouseEventArgs());
        Assert.Equal($"Filters{conditions}", Counted(page));
    }

    public static TheoryData<string, string, bool> WhatOvertakesWhat()
    {
        var all = new TheoryData<string, string, bool>();
        foreach (var (before, filter) in new[] { ("a word", "level = S22"), ("To Do", "level = S22"), ("a quick filter", "level = S22 and passed = false"), ("a cross", "") })
        foreach (var newestFirst in new[] { true, false })
            all.Add(before, filter.Length == 0 ? "songType = 'Remix'" : $"{filter} and songType = 'Remix'", newestFirst);
        return all;
    }

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [MemberData(nameof(WhatOvertakesWhat))]
    public Task APressInTheDrawerBuildsOnWhatIsStillOnItsWayAndIsNeverLost(string before, string filter, bool newestFirst) => Within(async () =>
    {
        var page = Open("?Filter=level = S22");
        _holdsLists = true;
        await DoAsync(page, before);
        await TurnAsync(page, isOpen: true);
        await PressAsync(page, "Remix");
        await TurnAsync(page, isOpen: false);

        await LetGoAsync(page, _heldLists, newestFirst);

        ExpectItToRest(page, before == "a word" ? $"/Charts?Text=slam&Filter={filter}" : $"/Charts?Filter={filter}");
        Assert.Equal(filter, _listed[^1].Filter);
        Assert.EndsWith(" step", Written(page), StringComparison.Ordinal);
    });

    [Theory]
    [Trait("Verifies", "CHLIST-018")]
    [InlineData("a cross", false, "songType = 'Remix'")]
    [InlineData("a cross", true, "songType = 'Remix'")]
    [InlineData("a quick filter", false, "level = S22 and songType = 'Remix' and passed = false")]
    [InlineData("a quick filter", true, "level = S22 and songType = 'Remix' and passed = false")]
    public Task WhatIsPressedOverTheListWaitsForTheDrawersAnswerThoughSomethingElseOvertakesIt(string then, bool hasSavedMeanwhile, string filter) => Within(async () =>
    {
        var page = Open("?Filter=level = S22");
        await TurnAsync(page, isOpen: true);
        _holdsLists = true;
        await PressAsync(page, "Remix");
        await TurnAsync(page, isOpen: false);
        if (hasSavedMeanwhile) await DoAsync(page, "To Do");
        await DoAsync(page, then);

        await LetGoAsync(page, _heldLists);

        ExpectItToRest(page, $"/Charts?Filter={filter}");
    });

    [Fact]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-015")]
    public Task WhoGoesBackAgainBeforeTheDrawersAnswerIsThereLeavesWhatWasDoneInItBehind() => Within(async () =>
    {
        var page = Open("?Filter=level = S22");
        await TurnAsync(page, isOpen: true);
        _holdsOffers = true;
        await PressAsync(page, "Remix");
        var shut = TurnAsync(page, isOpen: false);
        await page.InvokeAsync(() => page.Instance.Went("/Charts?Text=bee"));

        await LetGoAsync(page, _heldOffers);
        await shut;

        ExpectItToRest(page, "/Charts?Text=bee");
        Assert.Null(Written(page));
        Assert.DoesNotContain(_listed, asked => asked.Filter?.Contains("Remix", StringComparison.Ordinal) == true);
        Assert.Empty(page.FindAll(".fd-options"));
        await TurnAsync(page, isOpen: true);
        Assert.Equal(("", "bee"), (_offered[^1].Filter, _offered[^1].PlainSearch));
        await PressAsync(page, "Remix");
        page.WaitForAssertion(() => Assert.Equal("songType = 'Remix'", _listed[^1].Filter));
    });

    private static async Task DoAsync(Page page, string what)
    {
        var view = page.FindComponent<ChartListView>().Instance;
        await page.InvokeAsync(() =>
        {
            _ = what switch
            {
                "a word" => view.OnType.InvokeAsync("slam"),
                "To Do" => view.OnToDo.InvokeAsync(view.List.Charts.Charts[0].Chart),
                "a quick filter" => view.OnQuick.InvokeAsync(QuickFilterKind.NotPassed),
                _ => view.OnTakeOut.InvokeAsync(view.List.Page.Conditions.First(condition => condition.Text == "level = S22"))
            };
        });
    }

    private static void ExpectItToRest(Page page, string address) => page.WaitForAssertion(() =>
    {
        Assert.Null(page.Find("[data-cl-live]").GetAttribute("aria-busy"));
        Assert.Equal(address, AddressOf(page));
    }, LongerThanItEverTakes);

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [Trait("Verifies", "CHLIST-019")]
    [InlineData(true)]
    [InlineData(false)]
    public Task ADrawerOpenedWhileAllMixesAreOnTheirWayAsksAboutThemAndWhatIsPressedInItIsOneStepMore(bool listFirst) => Within(async () =>
    {
        var page = Open("");
        (_holdsLists, _holdsOffers) = (true, true);

        await page.InvokeAsync(() => { _ = page.FindComponent<ChartListView>().Instance.OnLook.InvokeAsync(ChartListMixes.All); });
        Assert.Equal("1 step", Written(page));
        var turned = TurnAsync(page, isOpen: true);
        if (listFirst) await LetGoAsync(page, _heldLists);
        await LetGoAsync(page, _heldOffers);
        await LetGoAsync(page, _heldLists);
        await turned;
        page.WaitForAssertion(() => Assert.Equal(33, _offered[^1].Mixes.Count));
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll(".fd-options .piu-chip")));

        await PressAsync(page, "Remix");
        page.WaitForAssertion(() => Assert.Equal(("songType = 'Remix'", 33), (_listed[^1].Filter, _listed[^1].Mixes.Count)));
        Assert.Equal(("1 step", "/Charts?Mixes=All"), (Written(page), AddressOf(page)));
        await TurnAsync(page, isOpen: false);

        Assert.Equal(("2 step", "/Charts?Mixes=All&Filter=songType = 'Remix'"), (Written(page), AddressOf(page)));
    });

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [Trait("Verifies", "CHLIST-022")]
    [InlineData("Options", true)]
    [InlineData("Options", false)]
    [InlineData("PQL", false)]
    public Task WhatTheDrawerAnswersOnceAllMixesArePressedIsStillSaidOfTheMixItWasPressedOn(string side, bool listFirst) => Within(async () =>
    {
        var page = Open("?Filter=passed = false");
        await TurnAsync(page, isOpen: true);
        if (side == "PQL") await page.FindAll("#filters .head .piu-seg input")[1].ChangeAsync(new ChangeEventArgs { Value = side });
        var help = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(It.IsAny<GetPqlHelpQuery>(), It.IsAny<CancellationToken>())).Returns(async (IRequest<PqlHelp> asked, CancellationToken _) =>
        {
            await help.Task;
            return _charts.Help("", how: _ => (GetPqlHelpQuery)asked);
        });
        (_holdsOffers, _holdsLists) = (true, true);

        var pressed = side == "PQL"
            ? page.Find(".fd-pql .piu-filterfield").TriggerEventAsync("onfilterasked", new FilterAskedEventArgs { Put = 1, Number = 1, Text = "passed = false and skill = 'Twists'", Caret = 35 })
            : PressAsync(page, "Twists");
        var shut = TurnAsync(page, isOpen: false);
        await page.InvokeAsync(() => { _ = page.FindComponent<ChartListView>().Instance.OnLook.InvokeAsync(ChartListMixes.All); });
        page.WaitForState(() => _heldLists.Count == 1, LongerThanItEverTakes);
        if (listFirst) await LetGoAsync(page, _heldLists);
        await LetGoAsync(page, _heldOffers);
        await page.InvokeAsync(help.SetResult);
        await LetGoAsync(page, _heldLists);
        await Task.WhenAll(pressed, shut);

        page.WaitForAssertion(() => Assert.Equal(("passed = false and skill = 'Twists'", 33, MixEnum.Phoenix2), (_listed[^1].Filter, _listed[^1].Mixes.Count, _listed[^1].FilterIsFrom?.Single())), LongerThanItEverTakes);
        page.WaitForAssertion(() => Assert.Equal("2 step", Written(page)), LongerThanItEverTakes);
    });
}
