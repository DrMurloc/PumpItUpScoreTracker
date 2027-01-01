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
            return Task.FromResult(_charts.Options("", how: _ => (GetFilterOptionsQuery)asked));
        });
        Mediator.Setup(m => m.Send(It.IsAny<GetChartListQuery>(), It.IsAny<CancellationToken>())).Returns((IRequest<ChartListPage> asked, CancellationToken _) => ListAsync((GetChartListQuery)asked));
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayersChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new PlayersCharts(new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>()));
        Services.AddMemoryCache();
        Services.AddSingleton<OpenedLists>();
        Services.AddScoped<ChartListAddressReader>();
        ComponentFactories.AddStub<ChartDetailsDialog>();
        this.RenderInteractive();
    }

    private Func<GetChartListQuery, Task> Meanwhile { get; set; } = _ => Task.CompletedTask;

    private void SignIn(bool isIn = true) => CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(isIn);

    private async Task<ChartListPage> ListAsync(GetChartListQuery asked)
    {
        _listed.Add(asked);
        await Meanwhile(asked);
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
    public async Task ACrossThatIsPressedWhileAnAnswerIsOutTakesItsConditionOutOfTheNewestFilter()
    {
        var (never, late) = (new TaskCompletionSource(), new TaskCompletionSource<FilterAsOptions>());
        var page = Open("?Filter=level = S22 and skill = 'Twists'");
        Meanwhile = asked => asked.Filter!.Contains("level = S22", StringComparison.Ordinal) ? never.Task : Task.CompletedTask;
        await page.Find(".piu-quick input").ChangeAsync(new ChangeEventArgs { Value = true });
        page.WaitForAssertion(() => Assert.Equal("level = S22 and skill = 'Twists' and passed = false", _listed[^1].Filter));
        Mediator.Setup(m => m.Send(It.IsAny<GetFilterOptionsQuery>(), It.IsAny<CancellationToken>())).Returns(late.Task);

        var press = page.FindAll(".cl-said .out")[0].ClickAsync(new MouseEventArgs());
        Assert.False(press.IsCompleted);
        late.SetResult(_charts.Options("level = S22 and skill = 'Twists' and passed = false"));
        await press;

        Assert.Equal("/Charts?Filter=skill = 'Twists' and passed = false", AddressOf(page));
        Assert.Null(page.Find("[data-cl-live]").GetAttribute("aria-busy"));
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
}
