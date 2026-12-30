using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class CommunityPageTests(StorybookFixture storybook) : SiteTest(storybook)
{
    private const string PlayerOne = "PlayerOne";
    private const string PlayerTwo = "PlayerTwo";

    private ILocator Session => Page.Locator("[data-cm-session]");

    private ILocator WhosSession => Session.Locator("[data-cm-name] .name");

    private ILocator Gains => Session.Locator("[data-cm-gains]");

    private ILocator Feed => Page.Locator("[data-cm-feed]");

    private ILocator Late => Feed.Locator("> .one");

    private ILocator Days => Page.Locator("[data-cm-days] input");

    private ILocator Rows => Page.Locator(".piu-board > .row:not(.pinned)");

    private ILocator Members => Page.Locator("[data-cm-member]:visible");

    private ILocator Find => Page.GetByRole(AriaRole.Searchbox);

    private ILocator Stat(string stat) => Page.Locator($".piu-statpicks [data-of={stat}]");

    private ILocator Tab(string name) => Page.Locator(".piu-tabs > a", new PageLocatorOptions { HasText = name });

    private ILocator Face(string player) => Page.Locator("[data-cm-field] li > button", new PageLocatorOptions { HasText = player });

    private ILocator RowOf(string player) => Rows.Filter(new LocatorFilterOptions { Has = Page.Locator($".piu-player > .name:text-is('{player}')") });

    private Task OpenAsync(Engine engine, bool phone = false) => OpenAsync("LiveCrew", engine, phone, page => page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce }));

    private async Task GoBackInTimeAsync(int days)
    {
        for (var day = 0; day < days; day++) await Days.PressAsync("ArrowLeft");
    }

    private Task MarkThePageAsync() => Page.EvaluateAsync("() => { window.isTheSamePage = true; }");

    private async Task IsTheSamePageAsync() => Assert.True(await Page.EvaluateAsync<bool>("window.isTheSamePage === true"));

    [Theory]
    [Trait("Verifies", "CBOARD-015")]
    [InlineData(Engine.Chrome)]
    public async Task WithoutAConnectionTheStatsTheFacesAndTheSessionsGoOn(Engine engine)
    {
        await OpenAsync(engine);
        await LoseTheConnectionAsync();

        await Button("The one before").ClickAsync();
        await Expect(WhosSession).ToHaveTextAsync(PlayerTwo);
        await Expect(Gains).ToHaveTextAsync("4 new passes");
        await Button("The one after").ClickAsync();
        await Expect(WhosSession).ToHaveTextAsync(PlayerOne);
        await Expect(Session.Locator("[data-cm-wins] .piu-chartname .name")).ToHaveTextAsync(SampleCrews.Song.Song.Name);
        await Expect(Session.Locator("[data-cm-wins] .piu-score .n")).ToHaveTextAsync("987,654");
        await Expect(Session.Locator("[data-cm-wins] .said b")).ToHaveTextAsync(SampleCrews.Title);
        await Expect(Face(PlayerOne)).ToHaveAttributeAsync("aria-current", "true");

        await Face(PlayerTwo).ClickAsync();
        await Expect(WhosSession).ToHaveTextAsync(PlayerTwo);
        await Stat("Titles").ClickAsync();
        await Expect(WhosSession).ToHaveTextAsync(PlayerOne);
        await Expect(Session.Locator("[data-cm-wins] > li")).ToHaveCountAsync(1);
        await Expect(Page.Locator("[data-cm-aloud]")).ToContainTextAsync($"the last by {PlayerOne}");
        await Expect(Face(PlayerOne)).ToHaveAttributeAsync("data-v", "1");
        await Expect(Face(PlayerTwo)).ToHaveAttributeAsync("data-v", "0");

        await Face(PlayerTwo).ClickAsync();
        await Expect(Stat("Played")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(WhosSession).ToHaveTextAsync(PlayerTwo);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ANameThatAStrangerTypedIsOnlyWords(Engine engine)
    {
        await OpenAsync(engine);

        await Face(SampleCrews.Stranger).ClickAsync();

        await Expect(WhosSession).ToHaveTextAsync(SampleCrews.Stranger);
        await Expect(Late.Nth(3).Locator(".piu-player > .name")).ToHaveTextAsync(SampleCrews.Stranger);
        await Expect(Page.Locator("img[src=x]")).ToHaveCountAsync(0);
        Assert.True(await Page.EvaluateAsync<bool>("window.strangers === undefined"));
    }

    [Theory]
    [Trait("Verifies", "CBOARD-019")]
    [InlineData(Engine.Chrome)]
    public async Task TheLatestSessionsStandByDayAndAStatOrADayNarrowsThem(Engine engine)
    {
        await OpenAsync(engine, phone: true);
        await MarkThePageAsync();
        await Tab("Latest").ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/LiveCrew?tab=latest");
        await Expect(Rows.First).ToBeHiddenAsync();
        await LoseTheConnectionAsync();

        await Expect(Late).ToHaveCountAsync(12);
        await Expect(Late.First.Locator(".piu-player > .name")).ToHaveTextAsync(PlayerOne);
        await Expect(Late.First.Locator("[data-cm-did]")).ToHaveTextAsync("21 new passes · 1 upscore");
        await Expect(Late.First.Locator(".cm-wins .piu-chartname .name")).ToHaveTextAsync(SampleCrews.Song.Song.Name);
        await Expect(Feed.Locator("> .day").First).ToHaveTextAsync("Yesterday");
        await Button("Show 6 more").PressAsync("Enter");
        await Expect(Late).ToHaveCountAsync(18);
        await Expect(Late.Nth(12).Locator("a").First).ToBeFocusedAsync();
        await Expect(Page.Locator("[data-cm-later]")).ToBeHiddenAsync();

        await Stat("Titles").ClickAsync();
        await Expect(Late).ToHaveCountAsync(1);
        await Expect(Late.Locator(".said b")).ToHaveTextAsync(SampleCrews.Title);
        await Expect(Late.Locator(".piu-chartname")).ToHaveCountAsync(0);
        await Stat("Titles").ClickAsync();

        await GoBackInTimeAsync(5);
        await Expect(Late).ToHaveCountAsync(1);
        await Expect(Late.Locator("[data-cm-did]")).ToHaveTextAsync("5 new passes");
        await Expect(Stat("Played")).ToHaveTextAsync("1 played");
        await Expect(Stat("Passes")).ToHaveTextAsync("+5 passes");
        await Expect(Gains).ToHaveTextAsync("5 new passes");
        await Stat("Titles").ClickAsync();
        await Expect(Feed).ToHaveTextAsync("No titles that day.");
        await Expect(Session).ToBeHiddenAsync();
        await Button("Back to now").ClickAsync();
        await Expect(Late).ToHaveCountAsync(1);
        await Expect(Page.Locator("[data-cm-covers]")).ToHaveTextAsync("Last 7 days");
        await IsTheSamePageAsync();
    }

    [Theory]
    [Trait("Verifies", "CBOARD-019")]
    [InlineData(Engine.Chrome)]
    public async Task WhatOnlyAPrivatePlayerDidIsSaidAsTheNumbersBesideItSayIt(Engine engine)
    {
        await OpenAsync(engine);
        await Tab("Latest").ClickAsync();

        await GoBackInTimeAsync(20);
        await Expect(Feed).ToHaveTextAsync("1 played");
        await Expect(Stat("Played")).ToHaveTextAsync("1 played");
        await Stat("Passes").ClickAsync();
        await Expect(Feed).ToHaveTextAsync("+6 passes");
    }

    [Theory]
    [Trait("Verifies", "CBOARD-011")]
    [Trait("Verifies", "CBOARD-012")]
    [Trait("Verifies", "CBOARD-013")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task PagesTurnTheReadersPlaceIsFoundAndARowOpensWithoutLeavingThePage(Engine engine)
    {
        await OpenAsync(engine);
        await MarkThePageAsync();
        await Expect(Rows).ToHaveCountAsync(50);

        await Page.Locator(".row.pinned a.go").ClickAsync();
        await Expect(RowOf("NIGHTJAR")).ToHaveAttributeAsync("data-mark", "you");
        await Expect(RowOf("NIGHTJAR").Locator(".open")).ToBeFocusedAsync();
        await Expect(Rows).ToHaveCountAsync(12);

        await Session.Locator("[data-cm-row]").ClickAsync();
        await Expect(RowOf(PlayerOne).Locator(".open")).ToBeFocusedAsync();
        await Expect(RowOf(PlayerOne)).ToBeInViewportAsync();
        await RowOf(PlayerOne).Locator(".open").PressAsync("Enter");
        await Expect(RowOf(PlayerOne).Locator(".cm-open")).ToHaveTextAsync("Top charts");
        await IsTheSamePageAsync();
    }

    [Theory]
    [Trait("Verifies", "CBOARD-012")]
    [Trait("Verifies", "MEMBERS-005")]
    [InlineData(Engine.Chrome)]
    public async Task WhatWasOpenedOrFoundWithoutAConnectionIsAskedForOnceItIsBack(Engine engine)
    {
        await OpenAsync(engine);
        await MarkThePageAsync();
        await Tab("Members").ClickAsync();
        await Expect(Members).ToHaveCountAsync(40);
        await LoseTheConnectionAsync();
        await Find.FillAsync("Player55");
        await Expect(Members).ToHaveCountAsync(1);
        await Expect(Members.Locator(".piu-iconbtn")).ToHaveCountAsync(0);
        await Tab("Ranking").ClickAsync();
        await RowOf(PlayerOne).Locator(".open").ClickAsync();
        await Expect(RowOf(PlayerOne).Locator(".cm-open")).ToBeVisibleAsync();
        await Expect(RowOf(PlayerOne).Locator(".cm-open")).ToHaveTextAsync("Not asked for yet");

        await GetTheConnectionBackAsync();

        await Expect(RowOf(PlayerOne).Locator(".cm-open")).ToHaveTextAsync("Top charts");
        await Tab("Members").ClickAsync();
        await Expect(Members.Locator(".piu-iconbtn")).ToBeVisibleAsync();
        await IsTheSamePageAsync();
    }

    [Theory]
    [Trait("Verifies", "CBOARD-011")]
    [InlineData(Engine.Chrome)]
    public async Task WithoutAConnectionALinkToAPageOpensThatPage(Engine engine)
    {
        await OpenAsync(engine);
        await LoseTheConnectionAsync();

        await Page.Locator(".piu-pager > .no").Nth(1).ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/LiveCrew?Page=2");
    }

    [Theory]
    [Trait("Verifies", "MEMBERS-001")]
    [InlineData(Engine.Chrome)]
    public async Task AMemberIsFoundAsTheyAreTypedAndTheRestComesWithAPress(Engine engine)
    {
        await OpenAsync(engine);
        await MarkThePageAsync();
        await Tab("Members").ClickAsync();
        await Expect(Members).ToHaveCountAsync(40);
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/LiveCrew?tab=members");
        var next = await Page.Locator("[data-cm-member]").Nth(40).GetAttributeAsync("data-cm-member");
        await Button("Show 22 more").PressAsync("Enter");
        await Expect(Members).ToHaveCountAsync(62);
        await Expect(Page.Locator($"[data-cm-member='{next}'] a")).ToBeFocusedAsync();

        Assert.Equal(1, await Find.EvaluateAsync<int>("box => { box.value = 'plàyerTWO'; box.dispatchEvent(new Event('input', { bubbles: true })); return document.querySelectorAll('[data-cm-member]:not([hidden])').length; }"));
        await LoseTheConnectionAsync();
        await Find.FillAsync("nobody");
        await Expect(Page.Locator("[data-cm-nobody]")).ToBeVisibleAsync();
        await Find.FillAsync("");
        await Expect(Members).ToHaveCountAsync(40);
        await Expect(Page.Locator("[data-cm-nobody]")).ToBeHiddenAsync();
        await Tab("Ranking").ClickAsync();
        await Expect(Rows).ToHaveCountAsync(50);
        await Expect(Rows.First).ToBeVisibleAsync();
        await IsTheSamePageAsync();
    }
}
