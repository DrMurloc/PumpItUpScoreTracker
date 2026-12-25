using System.Text.RegularExpressions;
using System.Web;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

[Collection("Storybook")]
public sealed class PanelTests(StorybookFixture storybook) : IAsyncLifetime
{
    private const string Here = "/TierLists/Single/21?mix=phoenix-2";

    private static readonly string Rival = PersonNamed("TWISTR", "#0212", "rival");

    private readonly List<string> _broken = [];
    private string _people = "[]";
    private IPage _page = null!;

    private ILocator Menu => _page.Locator("[data-panel=menu]");

    private ILocator Panel => _page.Locator("[data-panel=panel]");

    private ILocator Box => _page.Locator("[data-panel=box] input");

    private ILocator Mix => _page.Locator("[data-panel=mix]");

    private ILocator Mixes => _page.Locator("[data-panel=mixes]");

    private ILocator Rows => _page.Locator("[data-panel=list] [role=option]:visible");

    private ILocator Marked => _page.Locator("[role=option][aria-selected=true]");

    private ILocator Lit => _page.Locator("[data-panel=pages] [data-lit]");

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _page.CloseAsync();
        Assert.Empty(_broken);
    }

    private static string PersonNamed(string name, string? tag = null, string? mark = null)
    {
        return System.Text.Json.JsonSerializer.Serialize(new { name, tag, mark, picture = "https://piu.test/face.png", flag = "https://piu.test/flag.png", to = "/Player/7" });
    }

    private async Task OpenAsync(string address = Here, Engine engine = Engine.Chrome, int width = 1280, bool runsScripts = true,
        ReducedMotion motion = ReducedMotion.NoPreference)
    {
        _page = await storybook.BlankAsync(engine, new BrowserNewPageOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = 800 }, JavaScriptEnabled = runsScripts, ReducedMotion = motion
        }, _ => { });
        _page.PageError += (_, error) => _broken.Add(error);
        await _page.RouteAsync("**/Search/People/**", route => _people.Length == 0 ? route.AbortAsync()
            : route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = _people }));
        await _page.GotoAsync(address);
    }

    private async Task TypeAsync(string text)
    {
        await Box.ClickAsync();
        await Box.FillAsync(text);
        await Expect(_page.Locator("[data-panel=found] .sh-wait")).ToHaveCountAsync(0);
    }

    private static async Task<string[]> WordsOf(ILocator rows, string part = "[data-part=name]")
    {
        return (await rows.Locator(part).AllInnerTextsAsync()).Select(text => text.Trim()).ToArray();
    }

    private async Task ExpectOpenAsync()
    {
        await Expect(Panel).ToBeVisibleAsync();
        await Expect(Box).ToBeFocusedAsync();
        await Expect(Box).ToHaveValueAsync("");
        await Expect(Menu).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(Box).ToHaveAttributeAsync("aria-expanded", "true");
    }

    private async Task ExpectClosedAsync()
    {
        await Expect(Panel).ToBeHiddenAsync();
        await Expect(Menu).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(Box).ToHaveAttributeAsync("aria-expanded", "false");
    }

    private Task ExpectAddressAsync(string address)
    {
        return Expect(_page).ToHaveURLAsync(new Regex($"{Regex.Escape(address)}$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "NAV-025")]
    public async Task MenuTheBoxAndTheKeysOpenItAndEveryWayOutClosesIt(Engine engine)
    {
        await OpenAsync(engine: engine);
        var waysIn = new Func<Task>[]
        {
            () => Menu.ClickAsync(), () => Box.ClickAsync(), () => _page.Keyboard.PressAsync("Control+K"),
            () => _page.Keyboard.PressAsync("Meta+K"), () => _page.Keyboard.PressAsync("/")
        };
        var waysOut = new Func<Task>[]
        {
            () => Menu.ClickAsync(), () => _page.Keyboard.PressAsync("Escape"), () => _page.Mouse.ClickAsync(8, 700),
            () => _page.Keyboard.PressAsync("Control+K"), () => _page.Keyboard.PressAsync("Escape")
        };

        foreach (var (goIn, goOut) in waysIn.Zip(waysOut))
        {
            await goIn();
            await ExpectOpenAsync();
            await goOut();
            await ExpectClosedAsync();
        }
    }

    [Fact]
    [Trait("Verifies", "NAV-025")]
    public async Task ASlashInATextBoxIsASlash()
    {
        await OpenAsync();
        await _page.Locator("#own").FocusAsync();

        await _page.Keyboard.TypeAsync("a/b");

        await Expect(_page.Locator("#own")).ToHaveValueAsync("a/b");
        await ExpectClosedAsync();
    }

    [Fact]
    [Trait("Verifies", "NAV-025")]
    public async Task EscapeEmptiesTheBoxBeforeItCloses()
    {
        await OpenAsync();
        await TypeAsync("pumb");

        await _page.Keyboard.PressAsync("Escape");
        await ExpectOpenAsync();
        await Expect(_page.Locator("[data-panel=start]")).ToBeVisibleAsync();

        await _page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "NAV-025")]
    [Trait("Verifies", "CURMIX-002")]
    public async Task OnlyOneOfTheThreeIsOpen(Engine engine)
    {
        var own = "[data-panel=own]";
        await OpenAsync(engine: engine);

        await Mix.ClickAsync();
        await Expect(Mixes).ToBeVisibleAsync();
        await ExpectClosedAsync();

        await Menu.ClickAsync();
        await ExpectOpenAsync();
        await Expect(Mixes).ToBeHiddenAsync();

        await _page.Locator("[data-panel=face]").ClickAsync();
        await Expect(_page.Locator(own)).ToBeVisibleAsync();
        await ExpectClosedAsync();

        await Mix.ClickAsync();
        await Expect(Mixes).ToBeVisibleAsync();
        await Expect(_page.Locator(own)).ToBeHiddenAsync();
        await Mix.ClickAsync();
        await Expect(Mixes).ToBeHiddenAsync();
    }

    [Fact]
    [Trait("Verifies", "CURMIX-002")]
    public async Task MoreMixesOpensItsCollectionsInPlace()
    {
        await OpenAsync();
        await Mix.ClickAsync();
        await Expect(Mixes.GetByText("Fiesta EX", new LocatorGetByTextOptions { Exact = true })).ToBeHiddenAsync();

        await Mixes.GetByText("More Mixes").ClickAsync();
        await Mixes.GetByText("Fiesta", new LocatorGetByTextOptions { Exact = true }).First.ClickAsync();

        await Expect(Mixes.GetByText("Fiesta EX", new LocatorGetByTextOptions { Exact = true })).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "PAGE-003")]
    public async Task WithoutScriptsTheMenuOpensAndItsLinksWork(Engine engine)
    {
        await OpenAsync(engine: engine, runsScripts: false);

        await Menu.ClickAsync();
        await Expect(Panel).ToBeVisibleAsync();
        await Panel.GetByText("Overview").ClickAsync();

        await ExpectAddressAsync("/Leaderboards");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "PAGE-003")]
    [Trait("Verifies", "SEARCH-013")]
    [Trait("Verifies", "SEARCH-018")]
    [Trait("Verifies", "SEARCH-026")]
    public async Task ALevelAndEnterOpenTheFolderOnAPageThatNeverConnects(Engine engine)
    {
        await OpenAsync(engine: engine);
        await TypeAsync("d22");

        Assert.Equal(["Doubles 22"], await WordsOf(Marked));
        await Expect(Marked.Locator(".sh-where")).ToHaveTextAsync("Tier List");
        await Expect(Marked.Locator("img")).ToHaveAttributeAsync("src", new Regex("Phoenix2/d22", RegexOptions.None, TimeSpan.FromSeconds(1)));
        await _page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/TierLists/Double/22");
    }

    [Fact]
    [Trait("Verifies", "PAGE-003")]
    public async Task EnterPressedBeforeTheSongsAreThereIsNotLost()
    {
        var mayCome = new TaskCompletionSource();
        await OpenAsync();
        await _page.RouteAsync("**/Search/Songs/**", async route =>
        {
            await mayCome.Task;
            await route.ContinueAsync();
        });
        await _page.Keyboard.PressAsync("/");
        await _page.Keyboard.TypeAsync("d22");
        await _page.Keyboard.PressAsync("Enter");
        await Expect(_page.Locator("[data-panel=found] .sh-wait")).ToBeVisibleAsync();

        mayCome.SetResult();

        await ExpectAddressAsync("/TierLists/Double/22");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "NAV-025")]
    public async Task APanelOpenedBeforeTheScriptIsThereIsSetUpWhenItStarts(Engine engine)
    {
        var mayCome = new TaskCompletionSource();
        await OpenAsync(engine: engine);
        await _page.RouteAsync(new Regex("shell-panel.*js$", RegexOptions.None, TimeSpan.FromSeconds(1)), async route =>
        {
            await mayCome.Task;
            await route.ContinueAsync();
        });
        await _page.GotoAsync(Here, new PageGotoOptions { WaitUntil = WaitUntilState.Commit });
        await Menu.EvaluateAsync("menu => menu.click()");
        await Expect(Panel).ToBeVisibleAsync();
        await Expect(Marked).ToHaveCountAsync(0);

        mayCome.SetResult();

        await ExpectOpenAsync();
        await Expect(Marked).ToContainTextAsync("Import Scores");
        await _page.Keyboard.PressAsync("ArrowDown");
        await Expect(Marked).ToContainTextAsync("PUMBILITY");
        await _page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Pumbility");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-013")]
    public async Task FilesThatCannotBeReadLeaveNothingWaitingAndTheNextLetterTriesAgain()
    {
        const string songs = "**/Search/Songs/**";
        await OpenAsync();
        await _page.RouteAsync(songs, route => route.AbortAsync());
        await _page.Keyboard.PressAsync("/");
        await _page.Keyboard.TypeAsync("d2");
        await _page.Keyboard.PressAsync("Enter");
        await Expect(_page.Locator("[data-panel=found] .sh-wait")).ToHaveCountAsync(0);
        await Expect(Rows).ToHaveCountAsync(0);

        await _page.UnrouteAsync(songs);
        await _page.Keyboard.TypeAsync("2");

        await Expect(Marked).ToContainTextAsync("Doubles 22");
        await ExpectAddressAsync(Here);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task TheFilesAreAskedForWhenTheBoxIsReachedAndANameIsInNoAddress()
    {
        var asked = new List<IRequest>();
        await OpenAsync();
        _page.Request += (_, request) => asked.Add(request);
        await _page.Mouse.MoveAsync(8, 700);
        Assert.Empty(asked);

        await _page.RunAndWaitForRequestAsync(() => Box.HoverAsync(), "**/Search/Destinations/phoenix-2/en-US/*");
        Assert.Equal(2, asked.Count(request => request.Url.Contains("/Search/")));
        var people = await _page.RunAndWaitForRequestAsync(() => TypeAsync("twis"), "**/Search/People/phoenix-2");

        Assert.Equal(("POST", "name=twis"), (people.Method, people.PostData));
        Assert.DoesNotContain(asked, request => request.Url.Contains("twis"));
    }

    [Fact]
    [Trait("Verifies", "NAV-026")]
    [Trait("Verifies", "SEARCH-015")]
    public async Task ThePageAnswersWithItsLineAndLightsUpWhereItLives()
    {
        await OpenAsync();
        await TypeAsync("pumb");

        Assert.Equal(["PUMBILITY"], await WordsOf(Marked));
        await Expect(Marked.Locator("[data-part=line]")).ToHaveTextAsync("What to play next to raise your PUMBILITY");
        await Expect(Marked.Locator("kbd")).ToBeVisibleAsync();
        Assert.Equal(["PUMBILITY Calculator", "PUMBILITY Breakdown", "PUMBILITY tier list"],
            await WordsOf(_page.GetByRole(AriaRole.Group, new PageGetByRoleOptions { Name = "Pages" })));
        Assert.Equal(["pumbility-calculator", "pumbility", "pumbility-pumbility-breakdown"],
            await Lit.EvaluateAllAsync<string[]>("all => all.map(entry => entry.dataset.entry)"));
        await Expect(Panel.Locator("[data-entry=rivals]")).ToHaveCSSAsync("opacity", "0.32");

        await TypeAsync("d22");
        Assert.Equal(["tier-lists"], await Lit.EvaluateAllAsync<string[]>("all => all.map(entry => entry.dataset.entry)"));

        await TypeAsync("canada");
        Assert.Equal(["community:Canada"], await Lit.EvaluateAllAsync<string[]>("all => all.map(entry => entry.dataset.entry)"));

        await _page.Locator("[data-panel=empty]").ClickAsync();
        await Expect(Lit).ToHaveCountAsync(0);
        await Expect(Panel.Locator("[data-entry=rivals]")).ToHaveCSSAsync("opacity", "1");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-017")]
    [Trait("Verifies", "NAV-006")]
    public async Task ATournamentIsFoundByItsNameAndAWordThatFoundAPageStandsBesideIt()
    {
        await OpenAsync();
        await TypeAsync("friday");
        Assert.Equal(["Friday Bracket"], await WordsOf(Marked));
        await _page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Tournament/77777777-7777-7777-7777-777777777777/Qualifiers");

        await _page.GotoAsync(Here);
        await TypeAsync("planner");
        await Expect(_page.Locator("[data-id=march-of-murlocs-planner]")).ToHaveAttributeAsync("data-answer", "");
        await TypeAsync("clear");
        await Expect(Rows.Locator("[data-part=word]").First).ToHaveTextAsync("clear rate");
    }

    [Theory]
    [InlineData("import", "import-scores", "/Login?returnUrl=%2FUploadPhoenixScores")]
    [InlineData("my sessions", "my-sessions", "/Login?returnUrl=%2FPlayer%2FMe%2FSessions")]
    [InlineData("personalized breakdown", "tier-lists-personalized-breakdown", "/Login?returnUrl=%2FTierLists%2FDouble%2F18%2FBreakdown")]
    [Trait("Verifies", "SEARCH-017")]
    [Trait("Verifies", "SIGNIN-008")]
    public async Task AVisitorFindsAPageThatNeedsAnAccountAndItLeadsThereAfterSigningIn(string typed, string id, string address)
    {
        await OpenAsync($"{Here}&who=visitor");
        await TypeAsync(typed);

        await Expect(Marked).ToHaveAttributeAsync("data-id", id);
        await Expect(Marked.Locator(".sh-where")).ToHaveTextAsync("Sign in");
        await _page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync(address);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-019")]
    [Trait("Verifies", "SEARCH-026")]
    public async Task ASongIsOneRowWithTheBallsNearestYourLevelAndABallOpensItsChart()
    {
        await OpenAsync();
        await TypeAsync("gargoyle");

        Assert.Equal(["S22", "D20", "D23"], await BallsAsync(Marked));
        await Expect(Marked.Locator("[data-part=more]")).ToHaveTextAsync("+5");
        await Expect(Marked.Locator("kbd")).ToBeHiddenAsync();
        Assert.Equal(["Gargoyle - FULL SONG -"], await WordsOf(_page.GetByRole(AriaRole.Group, new PageGetByRoleOptions { Name = "Charts", Exact = true })));
        await Marked.Locator(".sh-ball").Nth(1).ClickAsync();

        await ExpectAddressAsync("/Charts/phoenix-2/gargoyle/d20");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-020")]
    public async Task ASongWithALevelIsThatChartAndSaysSoWhereItHasNone()
    {
        await OpenAsync();
        await TypeAsync("paradoxx s24");

        Assert.Equal(["PARADOXX - SHORT CUT -"], await WordsOf(Marked));
        Assert.Equal(["S24"], await BallsAsync(Marked, "[data-on]"));
        await Expect(Rows.Nth(1).Locator("[data-part=without]")).ToHaveTextAsync("No S24");
        await _page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/Charts/phoenix-2/paradoxx-short-cut/s24");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-020")]
    public async Task SeeAllOpensTheChartsOfThatLevel()
    {
        await OpenAsync();
        await TypeAsync("s26");

        var all = Panel.Locator("[data-part=all]");
        await Expect(all).ToHaveTextAsync(new Regex(@"^See all \d+$", RegexOptions.None, TimeSpan.FromSeconds(1)));
        await all.ClickAsync();

        await ExpectAddressAsync("/Charts?Type=Single&LevelMin=26&LevelMax=26");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-021")]
    public async Task ACountryIsFoundByItsNameInTheReadersLanguage()
    {
        await OpenAsync($"{Here}&language=pt-BR");
        await TypeAsync("brasil");

        Assert.Equal(["Brazil"], await WordsOf(Marked));
        await _page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/Community/Leaderboard?CommunityName=Brazil");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-015")]
    [Trait("Verifies", "SEARCH-022")]
    public async Task PeopleComeLastMoveNothingAndSayWhoTheyAreToYou()
    {
        var mayCome = new TaskCompletionSource();
        await OpenAsync();
        await _page.RouteAsync("**/Search/People/**", async route =>
        {
            await mayCome.Task;
            await route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = $"[{Rival}]" });
        });
        await Box.ClickAsync();
        await Box.FillAsync("twis");
        await Expect(_page.Locator("[data-panel=found] .sh-wait")).ToBeVisibleAsync();
        await Expect(Rows).ToHaveCountAsync(1);
        var before = await Rows.First.BoundingBoxAsync();
        await _page.Keyboard.PressAsync("ArrowRight");

        mayCome.SetResult();

        var person = Rows.Nth(1);
        await Expect(person).ToContainTextAsync("TWISTR");
        await Expect(person.Locator(".sh-mark")).ToHaveTextAsync("Rival");
        await Expect(person.Locator("[data-part=tag]")).ToHaveTextAsync("#0212");
        var after = await Rows.First.BoundingBoxAsync();
        Assert.Equal((before!.X, before.Y, before.Height), (after!.X, after.Y, after.Height));
        Assert.Equal(["Twist of Fate (feat. Ruriling)"], await WordsOf(Marked));
        await Expect(Marked.Locator("[data-on]")).ToHaveCountAsync(1);
        await _page.Keyboard.PressAsync("ArrowDown");
        await _page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Player/7");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-022")]
    public async Task WithoutTheServerOnlyPlayersAreMissing()
    {
        _people = "";
        await OpenAsync();
        await TypeAsync("gargoyle");
        await Expect(Panel.GetByText("Players need a connection. Everything else here works without one.")).ToBeVisibleAsync();
        await Expect(Rows).ToHaveCountAsync(2);

        await TypeAsync("zzqqxx");

        await Expect(Panel.GetByText("Players need a connection. Everything else here works without one.")).ToBeVisibleAsync();
        await Expect(Panel.Locator("[data-panel=nothing]")).ToBeHiddenAsync();
        await Expect(Rows).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-022")]
    public async Task SomebodyElsesNameIsPutInAsText()
    {
        _people = $"[{PersonNamed("<img src=x onerror=alert(1)>", "<b>")}]";
        await OpenAsync();
        await TypeAsync("zzqqxx");

        await Expect(Rows).ToHaveCountAsync(1);

        Assert.Equal(["<img src=x onerror=alert(1)>"], await WordsOf(Rows));
        Assert.Equal(["<b>"], await WordsOf(Rows, "[data-part=tag]"));
        await Expect(Rows.Locator("img")).ToHaveCountAsync(1);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-023")]
    [Trait("Verifies", "CURMIX-003")]
    public async Task EnterNeverSwitchesTheMixUnlessYouWalkedThere()
    {
        await OpenAsync();
        await TypeAsync("p1");
        await Expect(Rows).ToHaveCountAsync(1);
        Assert.Equal(["Switch to Phoenix"], await WordsOf(Rows));
        await Expect(Marked).ToHaveCountAsync(0);
        await _page.Keyboard.PressAsync("Enter");
        await Expect(Panel).ToBeVisibleAsync();

        await TypeAsync("phoenix");
        Assert.Equal(["Phoenix Score Calculator"], await WordsOf(Marked));
        await _page.Keyboard.PressAsync("ArrowUp");
        Assert.Equal(["Switch to Phoenix"], await WordsOf(Marked));
        await _page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync($"/Mix/Set?mix=Phoenix&redirectUrl={HttpUtility.UrlEncode(Here).Replace("%2f", "%2F").Replace("%3f", "%3F").Replace("%3d", "%3D")}");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-024")]
    public async Task NothingByThatNameGetsTheClosestOrPagesToStartWith()
    {
        await OpenAsync();
        await TypeAsync("gargoil");
        await Expect(Panel.Locator("[data-panel=nothing]")).ToHaveTextAsync("Nothing is called “gargoil” on Phoenix 2. Closest:");
        Assert.Equal(["Gargoyle", "Gargoyle - FULL SONG -"], await WordsOf(Rows));

        await TypeAsync("zzqqxx");
        await Expect(Panel.Locator("[data-panel=nothing]")).ToHaveTextAsync("Nothing is called “zzqqxx” on Phoenix 2.");
        Assert.Equal(["Import Scores", "PUMBILITY", "Tier Lists", "Weekly Charts"], await WordsOf(Rows));
        Assert.Equal(["Import Scores"], await WordsOf(Marked));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-014")]
    public async Task AnEmptyBoxHasSixPagesAndALevelToTry()
    {
        await OpenAsync();
        await Menu.ClickAsync();
        Assert.Equal(["Import Scores", "PUMBILITY", "Tier Lists", "Weekly Charts", "Titles", "Communities"], await WordsOf(Rows));
        Assert.Equal(["Import Scores"], await WordsOf(Marked));

        await _page.Locator("[data-panel=level]").ClickAsync();

        await Expect(Box).ToHaveValueAsync("D22");
        await Expect(Box).ToBeFocusedAsync();
        await Expect(Marked).ToContainTextAsync("Doubles 22");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "SEARCH-025")]
    public async Task TheKeysMoveOneMarkThroughRowsAndBallsAndGoRound(Engine engine)
    {
        await OpenAsync(engine: engine);
        await TypeAsync("gargoyle");
        await Expect(Rows).ToHaveCountAsync(2);

        await _page.Keyboard.PressAsync("ArrowUp");
        Assert.Equal(["Gargoyle - FULL SONG -"], await WordsOf(Marked));
        await _page.Keyboard.PressAsync("ArrowDown");
        Assert.Equal(["Gargoyle"], await WordsOf(Marked));
        await _page.Keyboard.PressAsync("ArrowLeft");
        Assert.Equal(["D23"], await BallsAsync(Marked, "[data-on]"));
        foreach (var ball in new[] { "S22", "D20" })
        {
            await _page.Keyboard.PressAsync("ArrowRight");
            Assert.Equal([ball], await BallsAsync(Marked, "[data-on]"));
        }

        await _page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Charts/phoenix-2/gargoyle/d20");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-025")]
    public async Task RightRunsToTheEndOfWhatIsTypedBeforeItReachesTheBalls()
    {
        await OpenAsync();
        await TypeAsync("gargoyle");
        await Box.EvaluateAsync("box => box.setSelectionRange(7, 7)");

        await _page.Keyboard.PressAsync("ArrowRight");
        await Expect(Marked.Locator("[data-on]")).ToHaveCountAsync(0);
        await _page.Keyboard.PressAsync("ArrowRight");

        Assert.Equal(["S22"], await BallsAsync(Marked, "[data-on]"));
    }

    [Theory]
    [InlineData("isComposing: true")]
    [InlineData("keyCode: 229")]
    [Trait("Verifies", "SEARCH-025")]
    public async Task AKeyThatStillPutsALetterTogetherTakesNoRow(string howTheBrowserSaysSo)
    {
        await OpenAsync();
        await TypeAsync("d22");

        await Box.EvaluateAsync($$"""
            box => ['Enter', 'ArrowDown'].forEach(key => box.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true, {{howTheBrowserSaysSo}} })))
            """);

        Assert.Equal(["Doubles 22"], await WordsOf(Marked));
        await ExpectAddressAsync(Here);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-025")]
    public async Task ThePointerMarksARowAndAPressAnywhereOnItTakesIt()
    {
        await OpenAsync();
        await TypeAsync("gargoyle");
        await Expect(Rows).ToHaveCountAsync(2);

        await Rows.Nth(1).HoverAsync();
        Assert.Equal(["Gargoyle - FULL SONG -"], await WordsOf(Marked));
        await Rows.Nth(1).ClickAsync(new LocatorClickOptions { Position = new Position { X = 4, Y = 4 } });

        await ExpectAddressAsync("/Charts/phoenix-2/gargoyle-full-song/s21");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-025")]
    public async Task AScreenReaderHearsASearchWithAListHowManyRowsAndWhichIsMarked()
    {
        await OpenAsync();
        await TypeAsync("gargoyle");
        await Expect(Rows).ToHaveCountAsync(2);

        await Expect(_page.GetByRole(AriaRole.Combobox, new PageGetByRoleOptions { Name = "Find a page, chart or player" })).ToBeFocusedAsync();
        await Expect(_page.Locator($"#{await Box.GetAttributeAsync("aria-controls")}")).ToHaveRoleAsync(AriaRole.Listbox);
        Assert.Equal(["1 of 2", "2 of 2"], await Rows.EvaluateAllAsync<string[]>(
            "rows => rows.map(row => `${row.getAttribute('aria-posinset')} of ${row.getAttribute('aria-setsize')}`)"));
        await Expect(Marked).ToHaveIdAsync((await Box.GetAttributeAsync("aria-activedescendant"))!);

        await _page.Keyboard.PressAsync("ArrowRight");
        await Expect(Marked.Locator("[data-on]")).ToHaveIdAsync((await Box.GetAttributeAsync("aria-activedescendant"))!);
        await Expect(Marked.Locator("[data-on]")).ToHaveAccessibleNameAsync("S22");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-025")]
    public async Task TabGoesFromTheBoxToTheRowsAndThenToTheMenu()
    {
        await OpenAsync();
        await TypeAsync("gargoyle");
        await Expect(Rows).ToHaveCountAsync(2);

        await _page.Keyboard.PressAsync("Tab");
        await Expect(Rows.First).ToBeFocusedAsync();
        await _page.Keyboard.PressAsync("ArrowDown");
        await Expect(Rows.Nth(1)).ToBeFocusedAsync();
        await _page.Keyboard.PressAsync("Tab");
        await Expect(Panel.Locator("[data-entry=tier-lists]")).ToBeFocusedAsync();
        await _page.Keyboard.PressAsync("Shift+Tab");
        await _page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/Charts/phoenix-2/gargoyle-full-song/s21");
    }

    [Theory]
    [InlineData(ReducedMotion.NoPreference, "0.9s", "0 1")]
    [InlineData(ReducedMotion.Reduce, "0s", "1")]
    [Trait("Verifies", "NAV-027")]
    public async Task ALightRunsFromThePressUntilTheNextPageIsThereAndStandsStillWithLessMotion(ReducedMotion motion, string lasts, string atFirst)
    {
        const string bar = "document.querySelector('[data-panel=bar]')";
        await OpenAsync(motion: motion);
        await _page.Locator("#here").ClickAsync();
        await Menu.ClickAsync();
        Assert.False(await _page.EvaluateAsync<bool>($"'leaving' in {bar}.dataset"));

        var light = await _page.EvaluateAsync<string[]>($$"""
            () => {
                document.getElementById('link').click();
                const light = getComputedStyle({{bar}}.querySelector('.sh-light'));
                return [String('leaving' in {{bar}}.dataset), light.transitionDuration, light.scale];
            }
            """);

        Assert.Equal(["true", lasts, atFirst], light);
        await ExpectAddressAsync("/TierLists/Single/21");
        Assert.False(await _page.EvaluateAsync<bool>($"'leaving' in {bar}.dataset"));
    }

    [Fact]
    [Trait("Verifies", "NAV-010")]
    [Trait("Verifies", "NAV-027")]
    public async Task ANewTabAndADownloadLeaveThePageAndTheLightAlone()
    {
        await OpenAsync();
        await Menu.ClickAsync();
        await _page.Context.RouteAsync("https://discord.gg/**", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/html", Body = "Discord" }));

        var tab = await _page.Context.RunAndWaitForPageAsync(() => Panel.Locator("[data-entry=discord]").ClickAsync());

        await tab.CloseAsync();
        await _page.RunAndWaitForDownloadAsync(() => _page.Locator("#file").ClickAsync());
        await ExpectAddressAsync(Here);
        await Expect(_page.Locator("[data-leaving]")).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "PAGE-010")]
    public async Task ThePagesOwnButtonOpensThePanelAndTheImportsDotIsOnYourFace()
    {
        await OpenAsync();
        await _page.Locator("#find").ClickAsync();
        await ExpectOpenAsync();

        await _page.EvaluateAsync("shell.setImportPulse(true)");
        await Expect(_page.Locator("[data-panel=importing]")).ToBeVisibleAsync();
        Assert.True(await _page.EvaluateAsync<bool>("isImporting"));
        await _page.EvaluateAsync("shell.setImportPulse(false)");
        await Expect(_page.Locator("[data-panel=importing]")).ToBeHiddenAsync();
    }

    [Fact]
    [Trait("Verifies", "NAV-001")]
    public async Task BelowNineHundredAndSixtyPixelsTheBarAndItsKeysAreNotThere()
    {
        await OpenAsync(width: 959);

        await _page.Keyboard.PressAsync("/");
        await _page.Keyboard.PressAsync("Control+K");
        await _page.EvaluateAsync("shell.openSearch()");

        await Expect(_page.Locator("[data-panel=bar]")).ToBeHiddenAsync();
        await Expect(Panel).ToBeHiddenAsync();
        Assert.True(await _page.EvaluateAsync<bool>("askedTheOldShell"));
    }

    [Theory]
    [InlineData("en-US", 980)]
    [InlineData("pt-BR", 980)]
    [InlineData("ja-JP", 980)]
    [InlineData("ko-KR", 980)]
    [InlineData("fr-FR", 980)]
    [InlineData("es-ES", 980)]
    [InlineData("es-MX", 980)]
    [InlineData("it-IT", 980)]
    [InlineData("en-ZW", 980)]
    [InlineData("pt-BR", 1280)]
    [InlineData("ja-JP", 1280)]
    [InlineData("ko-KR", 1280)]
    [Trait("Verifies", "NAV-026")]
    public async Task NothingIsCutOff(string language, int width)
    {
        await OpenAsync($"{Here}&language={language}&who=visitor", width: width);
        await Menu.ClickAsync();
        await ExpectNothingCutOffAsync();
        await TypeAsync("pumb");
        await ExpectNothingCutOffAsync();
        await TypeAsync("gargoyle s3");
        await Expect(Rows).ToHaveCountAsync(2);
        await ExpectNothingCutOffAsync();
        await TypeAsync("zzqqxx");
        await Expect(Panel.Locator("[data-panel=nothing]")).ToBeVisibleAsync();
        await ExpectNothingCutOffAsync();
    }

    private async Task ExpectNothingCutOffAsync()
    {
        Assert.Empty(await _page.EvaluateAsync<string[]>("""
            () => {
                const seen = [...document.querySelectorAll('[data-panel=bar] :is(.sh-title, .sh-title > *, .sh-where, .sh-say, h3, h4, [data-entry], .piu-btn, input)')].filter(e => e.checkVisibility());
                const ends = document.querySelector('[data-panel=panel]').getBoundingClientRect();
                const wide = document.createElement('canvas').getContext('2d');
                return seen.flatMap(e => {
                    const at = e.getBoundingClientRect(), found = [];
                    if (getComputedStyle(e).display !== 'inline' && (e.scrollWidth > e.clientWidth + 1 || !e.matches('.piu-btn') && e.scrollHeight > e.clientHeight + 3)) found.push(`is cut: ${e.scrollWidth} by ${e.scrollHeight} in ${e.clientWidth} by ${e.clientHeight}`);
                    if (e.closest('[data-panel=panel]') && at.right > ends.right) found.push('sticks out');
                    wide.font = getComputedStyle(e).font;
                    if (e.matches('input') && wide.measureText(e.placeholder).width > e.clientWidth) found.push('has no room for its words');
                    return found.map(what => `${e.textContent.trim() || e.placeholder} ${what}`);
                }).concat(document.documentElement.scrollWidth > innerWidth ? ['the page scrolls sideways'] : []);
            }
            """));
    }

    private static async Task<string[]> BallsAsync(ILocator row, string which = "")
    {
        return await row.Locator($".sh-ball{which} img").EvaluateAllAsync<string[]>("balls => balls.map(ball => ball.alt)");
    }
}
