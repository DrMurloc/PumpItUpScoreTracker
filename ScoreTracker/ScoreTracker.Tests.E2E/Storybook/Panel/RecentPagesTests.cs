using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

public sealed class RecentPagesTests(StorybookFixture storybook) : PanelTestBase(storybook)
{
    private const string PlayerOne = "11111111-1111-1111-1111-111111111111";
    private const string PlayerSix = "66666666-6666-6666-6666-666666666666";
    private const string Visitor = "visitor";

    private static readonly string[] SixPages = ["pumbility", "community:canada", "weekly-charts", "titles", "my-sessions", "rivals"];
    private static readonly string[] EightFolders = ["d22", "s22", "d23", "s20", "d21", "s23", "d20", "c3"];

    private ILocator RecentPages => Page.GetByRole(AriaRole.Group, new PageGetByRoleOptions { Name = "Recent pages" }).GetByRole(AriaRole.Option);

    private ILocator RecentFolders => Page.GetByRole(AriaRole.Group, new PageGetByRoleOptions { Name = "Recent folders" }).GetByRole(AriaRole.Option);

    private ILocator Start => Page.Locator("[data-panel=start]");

    private ILocator Clear => Panel.Locator("[data-part=clear]");

    private Task KeepAsync(string kept, string viewer = PlayerOne)
    {
        return Page.EvaluateAsync("([viewer, kept]) => localStorage.setItem(`recent-pages:${viewer}`, kept)", new[] { viewer, kept });
    }

    private Task KeepAsync(string[] pages, string[]? folders = null, string viewer = PlayerOne)
    {
        return KeepAsync(JsonSerializer.Serialize(new { pages, folders = folders ?? [] }), viewer);
    }

    private Task<string?> KeptAsync(string viewer = PlayerOne)
    {
        return Page.EvaluateAsync<string?>("viewer => localStorage.getItem(`recent-pages:${viewer}`)", viewer);
    }

    private async Task OpenWithAsync(string[] pages, string[]? folders = null, string address = "/Charts", int width = 1280, Engine engine = Engine.Chrome)
    {
        await OpenAsync(address, engine, width);
        await KeepAsync(pages, folders);
        await Menu.ClickAsync();
        await Expect(Panel.Locator(".sh-wait")).ToHaveCountAsync(0);
    }

    private async Task GoThroughAsync(params string[] addresses)
    {
        await OpenAsync(addresses[0]);
        foreach (var address in addresses.Skip(1)) await Page.GotoAsync(address);
    }

    private async Task ExpectNewHereAsync()
    {
        await Expect(Start).ToBeVisibleAsync();
        await Expect(RecentPages).ToHaveCountAsync(0);
        await Expect(RecentFolders).ToHaveCountAsync(0);
        await Expect(Panel.GetByText("Recent")).ToHaveCountAsync(0);
        await Expect(Clear).ToHaveCountAsync(0);
        Assert.Equal(["Import Scores"], await WordsOf(Marked));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "RECENT-001")]
    [Trait("Verifies", "RECENT-006")]
    [Trait("Verifies", "SEARCH-025")]
    public async Task TheKeysGoBackToWhereYouJustWere(Engine engine)
    {
        await OpenAsync("/Titles", engine);
        await Page.GotoAsync("/Pumbility");
        await Page.GotoAsync("/WeeklyCharts");

        await Page.Keyboard.PressAsync("Control+K");
        await Expect(RecentPages).ToHaveCountAsync(2);

        Assert.Equal(["PUMBILITY", "Titles"], await WordsOf(RecentPages));
        Assert.Equal(["My Progress", "My Progress"], await WordsOf(RecentPages, "[data-part=where]"));
        Assert.Equal(["PUMBILITY"], await WordsOf(Marked));
        await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Pumbility");
    }

    [Fact]
    [Trait("Verifies", "RECENT-001")]
    [Trait("Verifies", "SEARCH-014")]
    public async Task TheLastFivePagesStandAboveAndNothingToStartWith()
    {
        await OpenWithAsync(SixPages);

        Assert.Equal(["PUMBILITY", "Canada", "Weekly Charts", "Titles", "My Sessions"], await WordsOf(RecentPages));
        await Expect(RecentPages.Nth(1).Locator(".sh-where")).ToHaveTextAsync("Leaderboard");
        await Expect(RecentPages.Nth(1).Locator("[data-part=link]")).ToHaveAttributeAsync("href", "/Community/Leaderboard?CommunityName=Canada");
        await Expect(RecentPages.Nth(4).Locator("[data-part=link]")).ToHaveAttributeAsync("href", $"/Player/{PlayerOne}/Sessions");
        await Expect(Start).ToBeHiddenAsync();
        await Expect(Panel.Locator("[data-panel=try]")).ToBeHiddenAsync();
        await Expect(Rows).ToHaveCountAsync(5);
        Assert.True(await RecentPages.EvaluateAllAsync<bool>("rows => rows.every(row => row.closest('[data-clarity-mask=true]'))"));

        await TypeAsync("rivals");
        await Expect(RecentPages).ToHaveCountAsync(0);
        await Page.Keyboard.PressAsync("Escape");
        await Expect(RecentPages).ToHaveCountAsync(5);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-014")]
    public async Task WithOnePageThePagesToStartWithStandUnderItWithoutThatOne()
    {
        await OpenWithAsync(["pumbility"]);

        Assert.Equal(["PUMBILITY", "Import Scores", "Tier Lists", "Weekly Charts", "Titles", "Communities"], await WordsOf(Rows));
        await Expect(Panel.Locator("[data-panel=try]")).ToBeVisibleAsync();
        await Expect(Rows.Last).ToHaveAttributeAsync("aria-setsize", "6");
    }

    [Theory]
    [InlineData(980, 5)]
    [InlineData(1059, 5)]
    [InlineData(1060, 6)]
    [InlineData(1359, 6)]
    [InlineData(1360, 7)]
    [Trait("Verifies", "RECENT-002")]
    public async Task TheFoldersAreOneRowOfAsManyBallsAsThereIsRoomFor(int width, int balls)
    {
        await OpenWithAsync(SixPages, EightFolders, width: width);

        await Expect(RecentFolders).ToHaveCountAsync(1);
        Assert.Equal(EightFolders.Take(balls).Select(folder => folder.ToUpperInvariant()), await BallsAsync(RecentFolders));
        await ExpectNothingCutOffAsync();
        Assert.True(await Panel.Locator("[data-panel=answers]").EvaluateAsync<bool>("left => left.scrollWidth <= left.clientWidth"));

        await RecentFolders.Locator(".sh-ball").Nth(2).ClickAsync();
        await ExpectAddressAsync("/TierLists/Double/23");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "RECENT-002")]
    [Trait("Verifies", "SEARCH-025")]
    [Trait("Verifies", "SEARCH-026")]
    public async Task TheKeysWalkTheFoldersAndTheFirstIsTakenUnlessYouWalked(Engine engine)
    {
        await OpenWithAsync(["titles", "pumbility"], ["d22", "s22", "d23"], engine: engine);
        Assert.Empty(await BallsAsync(RecentFolders, "[data-on]"));

        await Page.Keyboard.PressAsync("ArrowUp");
        Assert.Equal(["D22"], await BallsAsync(RecentFolders, "[data-on]"));
        await Expect(RecentFolders).ToHaveAttributeAsync("aria-selected", "true");
        await Page.Keyboard.PressAsync("ArrowLeft");
        Assert.Equal(["D23"], await BallsAsync(RecentFolders, "[data-on]"));
        await Page.Keyboard.PressAsync("ArrowRight");
        await Page.Keyboard.PressAsync("ArrowRight");
        Assert.Equal(["S22"], await BallsAsync(RecentFolders, "[data-on]"));
        await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/TierLists/Single/22");
        await Page.WaitForLoadStateAsync();

        await Page.GotoAsync("/Charts");
        await Menu.ClickAsync();
        await Expect(RecentFolders).ToHaveCountAsync(1);
        await Page.Keyboard.PressAsync("ArrowUp");
        await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/TierLists/Single/22");
    }

    [Fact]
    [Trait("Verifies", "RECENT-002")]
    public async Task ThePointerRingsNoBallAndAPressBesideThemOpensTheFirst()
    {
        await OpenWithAsync(["titles", "pumbility"], ["d22", "s22"]);

        await RecentFolders.Locator(".sh-ball").Nth(1).HoverAsync();
        await Expect(RecentFolders).ToHaveAttributeAsync("aria-selected", "true");
        Assert.Empty(await BallsAsync(RecentFolders, "[data-on]"));
        await RecentFolders.ClickAsync(new LocatorClickOptions { Position = new Position { X = 300, Y = 20 } });

        await ExpectAddressAsync("/TierLists/Double/22");
    }

    [Fact]
    [Trait("Verifies", "RECENT-003")]
    public async Task WhatWasOpenedIsKeptOnceTheNewestFirstAsNothingButIds()
    {
        await GoThroughAsync("/Titles", "/Community/Leaderboard?CommunityName=Canada", "/Pumbility?from=a-friend", "/TierLists/Double/22?TierListType=Pass",
            "/community/leaderboard?communityname=canada", "/Titles", "/TierLists");

        Assert.Equal("""{"pages":["titles","community:canada","pumbility"],"folders":["d22"]}""", await KeptAsync());
        Assert.Equal(1, await Page.EvaluateAsync<int>("localStorage.length"));
    }

    [Fact]
    [Trait("Verifies", "RECENT-003")]
    public async Task TwentyOfEachAreKeptSoWhatIsHiddenLeavesNoHoles()
    {
        var gone = Enumerable.Range(1, 16).Select(at => $"gone-{at}").ToArray();
        await OpenAsync("/Charts");
        await KeepAsync([.. gone, .. SixPages], [.. Enumerable.Range(1, 25).Select(level => $"d{level}")]);

        await Page.GotoAsync("/TierLists/Single/21");
        await Page.GotoAsync("/Titles");
        await Menu.ClickAsync();
        await Expect(RecentPages).ToHaveCountAsync(3);

        Assert.Equal(["PUMBILITY", "Canada", "Weekly Charts"], await WordsOf(RecentPages));
        Assert.Equal((20, 20), await Page.EvaluateAsync<int[]>(
            "viewer => { const { pages, folders } = JSON.parse(localStorage.getItem(`recent-pages:${viewer}`)); return [pages.length, folders.length]; }", PlayerOne) is [var pages, var folders] ? (pages, folders) : default);
    }

    [Fact]
    [Trait("Verifies", "RECENT-004")]
    [Trait("Verifies", "RECENT-006")]
    public async Task AFolderSteppedToWithoutAPageLoadIsKeptAndTheOneYouAreOnIsLeftOut()
    {
        await OpenAsync("/TierLists/Double/20");
        await Page.EvaluateAsync("history.replaceState(null, '', '/TierLists/Double/20?TierListType=Pass')");
        await Page.EvaluateAsync("history.pushState(null, '', '/TierLists/Double/21?TierListType=Pass')");
        await Page.EvaluateAsync("history.pushState(null, '', '/TierLists/CoOp/3?TierListType=Pass')");

        await Menu.ClickAsync();
        await Expect(RecentFolders).ToHaveCountAsync(1);

        Assert.Equal(["D21", "D20"], await BallsAsync(RecentFolders));
        Assert.Equal("""{"pages":[],"folders":["c3","d21","d20"]}""", await KeptAsync());
    }

    [Fact]
    [Trait("Verifies", "RECENT-006")]
    public async Task GoingBackLeavesOutTheFolderYouAreOnAgain()
    {
        await OpenAsync("/TierLists/Double/20");
        foreach (var level in new[] { 21, 22, 23 })
            await Page.EvaluateAsync($"history.pushState(null, '', '/TierLists/Double/{level}?TierListType=Pass')");
        await Page.EvaluateAsync("new Promise(arrived => { addEventListener('popstate', arrived, { once: true }); history.back(); }).then(() => {})");

        await Menu.ClickAsync();
        await Expect(RecentFolders).ToHaveCountAsync(1);

        Assert.Equal(["D23", "D21", "D20"], await BallsAsync(RecentFolders));
    }

    [Fact]
    [Trait("Verifies", "RECENT-004")]
    [Trait("Verifies", "RECENT-007")]
    public async Task AnOlderMixKeepsNoFolderAndShowsNone()
    {
        await OpenAsync("/TierLists/Double/20?mix=xx");
        await Page.EvaluateAsync("history.pushState(null, '', '/TierLists/Double/21')");
        Assert.Null(await KeptAsync());

        await KeepAsync(["titles", "rivals"], ["d22"]);
        await Page.GotoAsync("/Charts?mix=xx");
        await Menu.ClickAsync();

        await Expect(RecentPages).ToHaveCountAsync(2);
        await Expect(RecentFolders).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData("/Communities/Invite/3f1a5a1e-0000-0000-0000-000000000000")]
    [InlineData("/TierLists")]
    [Trait("Verifies", "RECENT-005")]
    public async Task AnAddressThatIsNoPageToGoBackToIsNotKept(string address)
    {
        await OpenAsync(address);

        Assert.Equal(0, await Page.EvaluateAsync<int>("localStorage.length"));
        await Menu.ClickAsync();
        await ExpectNewHereAsync();
    }

    [Fact]
    [Trait("Verifies", "RECENT-007")]
    public async Task APageTheMixLacksIsBackWhereTheMixHasItAndNamesAreInThePagesLanguage()
    {
        string[] pages = ["pumbility", "titles", "community:example crew"];
        await OpenWithAsync(pages, address: "/Charts?mix=xx");
        Assert.Equal(["Titles", "Example Crew"], await WordsOf(RecentPages));

        await Page.GotoAsync("/Charts?language=ja-JP");
        await Menu.ClickAsync();
        await Expect(Panel.Locator("[data-recent]")).ToHaveCountAsync(3);

        Assert.Equal(["PUMBILITY", "タイトル", "Example Crew"], await WordsOf(Panel.Locator("[data-recent]")));
    }

    [Fact]
    [Trait("Verifies", "RECENT-007")]
    public async Task ACommunityTheViewerMayNotOpenIsNotShown()
    {
        await OpenAsync("/Charts?who=visitor");
        await KeepAsync(["community:example crew", "community:canada", "titles", "import-scores"], viewer: Visitor);

        await Menu.ClickAsync();
        await Expect(RecentPages).ToHaveCountAsync(3);

        Assert.Equal(["Canada", "Titles", "Import Scores"], await WordsOf(RecentPages));
        await Expect(RecentPages.Last.Locator(".sh-where")).ToHaveTextAsync("Sign in");
        await Expect(RecentPages.Last.Locator("[data-part=link]")).ToHaveAttributeAsync("href", "/Login?returnUrl=%2FUploadPhoenixScores");
    }

    [Fact]
    [Trait("Verifies", "RECENT-008")]
    public async Task EachAccountAndTheVisitorsHaveAListOfTheirOwn()
    {
        await GoThroughAsync("/Titles", "/TierLists/Double/22", "/Charts?who=playersix");
        await Menu.ClickAsync();
        await ExpectNewHereAsync();

        await Page.GotoAsync("/WeeklyCharts?who=visitor");
        await Menu.ClickAsync();
        await Expect(Start).ToBeVisibleAsync();
        await Expect(RecentPages).ToHaveCountAsync(0);

        await Page.GotoAsync("/Pumbility");
        await Menu.ClickAsync();
        await Expect(RecentPages).ToHaveCountAsync(1);
        Assert.Equal(["Titles"], await WordsOf(RecentPages));
        Assert.Equal(["D22"], await BallsAsync(RecentFolders));
        Assert.Equal("""{"pages":["charts"],"folders":[]}""", await KeptAsync(PlayerSix));
        Assert.Equal("""{"pages":["weekly-charts"],"folders":[]}""", await KeptAsync(Visitor));
    }

    [Fact]
    [Trait("Verifies", "RECENT-008")]
    public async Task TheListsAreSentNowhere()
    {
        var sent = new List<string>();
        await OpenAsync("/Charts");
        await KeepAsync(["titles", "community:canada"], ["d22"]);
        Page.Request += (_, request) => { if (request.ResourceType != "image") sent.Add($"{request.Url} {request.PostData} {string.Join(' ', request.Headers.Values)}"); };

        await Page.GotoAsync("/WeeklyCharts");
        await Menu.ClickAsync();
        await Expect(RecentPages).ToHaveCountAsync(2);

        Assert.NotEmpty(sent);
        Assert.All(new[] { "titles", "canada", "d22" }, id => Assert.DoesNotContain(sent, each => each.Contains(id, StringComparison.OrdinalIgnoreCase)));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "RECENT-008")]
    public async Task ABrowserThatKeepsNothingShowsWhatSomebodyNewSees(Engine engine)
    {
        await OpenAsync("/Panel", engine);
        await Page.AddInitScriptAsync("Object.defineProperty(window, 'localStorage', { get() { throw new DOMException('Not here', 'SecurityError'); } });");

        await Page.GotoAsync("/Titles");
        await Page.GotoAsync("/Pumbility");
        await Menu.ClickAsync();
        await ExpectNewHereAsync();
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/UploadPhoenixScores");
    }

    [Theory]
    [InlineData("not json {")]
    [InlineData("null")]
    [InlineData("7")]
    [InlineData("\"titles\"")]
    [InlineData("[\"titles\"]")]
    [InlineData("""{"pages":"titles","folders":{"length":2}}""")]
    [InlineData("""{"pages":[null,7,{"id":"titles"},["titles"],"<img src=x onerror=alert(1)>","javascript:alert(1)","https://example.test","community:<b>Nobody</b>","__proto__","constructor","d22"],"folders":["titles","d99","toString",22]}""")]
    [Trait("Verifies", "RECENT-008")]
    public async Task WhatAStrangerWroteThereShowsNothingAndBreaksNothing(string written)
    {
        await OpenAsync("/Panel");
        await KeepAsync(written);

        await Menu.ClickAsync();
        await Expect(Panel.Locator(".sh-wait")).ToHaveCountAsync(0);
        await ExpectNewHereAsync();
        await Page.GotoAsync("/Titles");

        Assert.StartsWith("""{"pages":["titles",""", (await KeptAsync())!.Replace("[\"titles\"]", "[\"titles\",]"));
    }

    [Fact]
    [Trait("Verifies", "RECENT-001")]
    public async Task APageWrittenTwiceIsShownOnce()
    {
        await OpenWithAsync(["titles", "titles", "pumbility", "titles"], ["d22", "d22"]);

        Assert.Equal(["Titles", "PUMBILITY"], await WordsOf(RecentPages));
        Assert.Equal(["D22"], await BallsAsync(RecentFolders));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "RECENT-009")]
    public async Task TheCrossTakesOnePageOutAndTheNextNewestTakesItsSpot(Engine engine)
    {
        await OpenWithAsync(SixPages, engine: engine);
        var cross = RecentPages.Nth(1).Locator("[data-part=forget]");
        await Expect(cross).ToBeHiddenAsync();

        await RecentPages.Nth(1).HoverAsync();
        await Expect(cross).ToHaveAccessibleNameAsync("Forget Canada");
        await cross.ClickAsync();

        await ExpectAddressAsync("/Charts");
        await ExpectOpenAsync();
        Assert.Equal(["PUMBILITY", "Weekly Charts", "Titles", "My Sessions", "Rivals"], await WordsOf(RecentPages));
        Assert.Equal(["Weekly Charts"], await WordsOf(Marked));

        await Page.GotoAsync("/Community/Leaderboard?CommunityName=Canada");
        await Page.GotoAsync("/Charts");
        await Menu.ClickAsync();
        await Expect(RecentPages).ToHaveCountAsync(5);
        Assert.Equal("Canada", (await WordsOf(RecentPages))[0]);
    }

    [Fact]
    [Trait("Verifies", "RECENT-009")]
    [Trait("Verifies", "SEARCH-025")]
    public async Task DeleteTakesTheMarkedPageOutWhileTheBoxIsEmptyAndNothingElse()
    {
        await OpenWithAsync(["pumbility", "titles", "rivals"]);
        await Page.Keyboard.PressAsync("ArrowUp");
        await Page.Keyboard.PressAsync("Delete");
        Assert.Equal(["PUMBILITY", "Titles"], await WordsOf(Rows));
        Assert.Equal(["Titles"], await WordsOf(Marked));

        await TypeAsync("titles");
        await Page.Keyboard.PressAsync("Home");
        await Page.Keyboard.PressAsync("Delete");
        await Expect(Box).ToHaveValueAsync("itles");
        await Page.Keyboard.PressAsync("Escape");
        Assert.Equal(["PUMBILITY", "Titles"], await WordsOf(Rows));

        await Page.Keyboard.PressAsync("Delete");
        await Page.Keyboard.PressAsync("Delete");
        await ExpectNewHereAsync();
        await Page.Keyboard.PressAsync("Delete");
        await Expect(Rows).ToHaveCountAsync(6);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "RECENT-010")]
    [Trait("Verifies", "SEARCH-014")]
    public async Task ClearEmptiesBothListsOfThisAccount(bool hasPages)
    {
        await OpenAsync("/Charts");
        await KeepAsync(["titles"], ["s20"], PlayerSix);
        await KeepAsync(hasPages ? SixPages : [], EightFolders);
        await Menu.ClickAsync();
        await Expect(Clear).ToHaveCountAsync(1);
        await Expect(Clear.Locator("xpath=ancestor::h3")).ToContainTextAsync(hasPages ? "Recent pages" : "Recent folders");

        await Clear.ClickAsync();

        await ExpectNewHereAsync();
        await Expect(Box).ToBeFocusedAsync();
        Assert.Null(await KeptAsync());
        Assert.Equal("""{"pages":["titles"],"folders":["s20"]}""", await KeptAsync(PlayerSix));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "RECENT-001")]
    [Trait("Verifies", "PAGE-003")]
    public async Task EnterPressedBeforeTheNamesAreThereWaitsForThemAndOpensNothingElse(bool comes)
    {
        var mayCome = new TaskCompletionSource();
        await OpenAsync("/Charts");
        await KeepAsync(["titles", "pumbility"]);
        await Page.RouteAsync("**/Search/Destinations/**", async route =>
        {
            await mayCome.Task;
            await (comes ? route.ContinueAsync() : route.AbortAsync());
        });
        await Page.Keyboard.PressAsync("Control+K");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Panel.Locator("[data-panel=recent] .sh-wait")).ToBeVisibleAsync();
        await Expect(Rows).ToHaveCountAsync(0);

        mayCome.SetResult();

        if (comes) await ExpectAddressAsync("/Titles");
        else
        {
            await ExpectNewHereAsync();
            await ExpectAddressAsync("/Charts");

            await Page.UnrouteAsync("**/Search/Destinations/**");
            await Menu.ClickAsync();
            await Menu.ClickAsync();
            await Expect(RecentPages).ToHaveCountAsync(2);
            await ExpectAddressAsync("/Charts");
        }
    }

    [Theory]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Safari, false)]
    [Trait("Verifies", "RECENT-001")]
    [Trait("Verifies", "NAV-025")]
    public async Task APanelOpenedBeforeTheScriptShowsWhereYouWereOnceItKnowsAndEnterOpensNothingElse(Engine engine, bool pressesEnter)
    {
        var script = new TaskCompletionSource();
        var names = new TaskCompletionSource();
        await OpenAsync("/Charts", engine);
        await KeepAsync(["titles", "pumbility"], ["d22"]);
        await Page.RouteAsync(new Regex("shell-panel.*js$", RegexOptions.None, TimeSpan.FromSeconds(1)), async route =>
        {
            await script.Task;
            await route.ContinueAsync();
        });
        await Page.RouteAsync("**/Search/Destinations/**", async route =>
        {
            await names.Task;
            await route.ContinueAsync();
        });
        await Page.GotoAsync("/Charts", new PageGotoOptions { WaitUntil = WaitUntilState.Commit });
        await Menu.EvaluateAsync("menu => menu.click()");
        await Expect(Start).ToBeVisibleAsync();

        script.SetResult();
        await Expect(Panel.Locator("[data-panel=recent] .sh-wait")).ToBeVisibleAsync();
        await ExpectOpenAsync();
        await Expect(Rows).ToHaveCountAsync(0);
        if (pressesEnter) await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Charts");

        names.SetResult();
        if (pressesEnter)
        {
            await ExpectAddressAsync("/Titles");
            return;
        }

        await Expect(RecentPages).ToHaveCountAsync(2);
        Assert.Equal(["Titles"], await WordsOf(Marked));
        await ExpectAddressAsync("/Charts");
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("pt-BR")]
    [InlineData("ja-JP")]
    [InlineData("ko-KR")]
    [InlineData("fr-FR")]
    [InlineData("es-ES")]
    [InlineData("es-MX")]
    [InlineData("it-IT")]
    [InlineData("en-ZW")]
    [Trait("Verifies", "NAV-026")]
    public async Task NothingOfItIsCutOff(string language)
    {
        await OpenAsync($"/Charts?language={language}", width: 980);
        foreach (var pages in new[]
                 {
                     new[] { "official-leaderboards-what-it-takes", "community:united states of america", "phoenix-score-calculator", "weekly-charts", "march-of-murlocs" },
                     ["pumbility-pumbility-breakdown", "import-scores", "official-leaderboards-popularity", "chart-randomizer", "titles"]
                 })
        {
            await KeepAsync(pages, EightFolders);
            await Menu.ClickAsync();
            await Expect(Panel.Locator("[data-recent]")).ToHaveCountAsync(5);
            await ExpectNothingCutOffAsync();
            await Menu.ClickAsync();
        }
    }
}
