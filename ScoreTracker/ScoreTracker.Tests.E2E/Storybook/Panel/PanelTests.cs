using System.Text.RegularExpressions;
using System.Web;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

public sealed class PanelTests(StorybookFixture storybook) : PanelTestBase(storybook)
{
    private const string WithoutAFlag = """{"name":"PlayerTwo","tag":null,"mark":"you","picture":"https://piu.test/face.png","country":null,"flag":null,"to":"/Player/2"}""";

    private static readonly string Rival = PersonNamed("TWISTR", "#0212", "rival");
    private static readonly string SomebodyInYourCommunity = PersonNamed("PlayerSixteen", "#0212", "community");

    private static string PersonNamed(string name, string? tag = null, string? mark = null)
    {
        return System.Text.Json.JsonSerializer.Serialize(new { name, tag, mark, picture = "https://piu.test/face.png", country = "Brazil", flag = "https://piu.test/flag.png", to = "/Player/7" });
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
            () => Menu.ClickAsync(), () => Box.ClickAsync(), () => Page.Keyboard.PressAsync("Control+K"),
            () => Page.Keyboard.PressAsync("Meta+K"), () => Page.Keyboard.PressAsync("/")
        };
        var waysOut = new Func<Task>[]
        {
            () => Menu.ClickAsync(), () => Page.Keyboard.PressAsync("Escape"), () => Page.Mouse.ClickAsync(8, 700),
            () => Page.Keyboard.PressAsync("Control+K"), () => Page.Keyboard.PressAsync("Escape")
        };

        foreach (var (goIn, goOut) in waysIn.Zip(waysOut))
        {
            await goIn();
            await ExpectOpenAsync();
            await goOut();
            await ExpectClosedAsync();
        }

        await TypeAsync("pumb");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectOpenAsync();
        await Expect(Panel.Locator("[data-panel=start]")).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync();

        await Page.Locator("#own").FocusAsync();
        await Page.Keyboard.TypeAsync("a/b");
        await Expect(Page.Locator("#own")).ToHaveValueAsync("a/b");
        await ExpectClosedAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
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

        await Page.Locator("[data-panel=face]").ClickAsync();
        await Expect(Page.Locator(own)).ToBeVisibleAsync();
        await ExpectClosedAsync();

        await Mix.ClickAsync();
        await Expect(Mixes).ToBeVisibleAsync();
        await Expect(Page.Locator(own)).ToBeHiddenAsync();
        await Mix.ClickAsync();
        await Expect(Mixes).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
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
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/TierLists/Double/22");
    }

    [Fact]
    [Trait("Verifies", "PAGE-003")]
    public async Task EnterPressedBeforeTheSongsAreThereIsNotLost()
    {
        var mayCome = new TaskCompletionSource();
        await OpenAsync();
        await Page.RouteAsync("**/Search/Songs/**", async route =>
        {
            await mayCome.Task;
            await route.ContinueAsync();
        });
        await Page.Keyboard.PressAsync("/");
        await Page.Keyboard.TypeAsync("d22");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Panel.Locator("[data-panel=found] .sh-wait")).ToBeVisibleAsync();

        mayCome.SetResult();

        await ExpectAddressAsync("/TierLists/Double/22");
    }

    [Theory]
    [Trait("Verifies", "NAV-025")]
    [InlineData(Engine.Chrome, 1280)]
    [InlineData(Engine.Safari, 390)]
    [Trait("Verifies", "PAGE-003")]
    public async Task APanelOpenedBeforeTheScriptIsThereIsSetUpWhenItStarts(Engine engine, int width)
    {
        var (script, mayCome) = (new Regex("shell-panel.*js$", RegexOptions.None, TimeSpan.FromSeconds(1)), new TaskCompletionSource());
        await OpenAsync(engine: engine, width: width);
        await Page.RouteAsync(script, route => route.AbortAsync());
        await Page.GotoAsync(Here);
        await Menu.EvaluateAsync("menu => menu.click()");
        await Expect(Panel).ToBeVisibleAsync();
        await Expect(Marked).ToHaveCountAsync(0);
        await Panel.Locator("[data-entry=titles]").EvaluateAsync("link => link.click()");
        await ExpectAddressAsync("/Titles");
        await StorybookFixture.UntilItHasLoadedAsync(Page);

        await Page.RouteAsync(script, async route =>
        {
            await mayCome.Task;
            await route.ContinueAsync();
        });
        await Page.GotoAsync(Here, new PageGotoOptions { WaitUntil = WaitUntilState.Commit });
        await Menu.EvaluateAsync("menu => menu.click()");
        await Expect(Panel).ToBeVisibleAsync();
        if (width < 960)
        {
            await Back.EvaluateAsync("back => back.click()");
            await Expect(Panel).ToBeHiddenAsync();
            await Menu.EvaluateAsync("menu => menu.click()");
            await Expect(Panel).ToBeVisibleAsync();
            await Expect(Box).ToBeFocusedAsync();
        }

        mayCome.SetResult();
        await StorybookFixture.UntilItHasLoadedAsync(Page);

        await ExpectOpenAsync();
        await Expect(Marked).ToContainTextAsync("Import Scores");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(Marked).ToContainTextAsync("PUMBILITY");
        await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Pumbility");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-013")]
    public async Task FilesThatCannotBeReadLeaveNothingWaitingAndTheNextLetterTriesAgain()
    {
        const string songs = "**/Search/Songs/**";
        await OpenAsync();
        await Page.RouteAsync(songs, route => route.AbortAsync());
        await Page.Keyboard.PressAsync("/");
        await Page.Keyboard.TypeAsync("d2");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Panel.Locator("[data-panel=found] .sh-wait")).ToHaveCountAsync(0);
        await Expect(Rows).ToHaveCountAsync(0);

        await Page.UnrouteAsync(songs);
        await Page.Keyboard.TypeAsync("2");

        await Expect(Marked).ToContainTextAsync("Doubles 22");
        await ExpectAddressAsync(Here);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task TheFilesAreAskedForWhenTheBoxIsReachedAndANameIsInNoAddress()
    {
        var asked = new List<IRequest>();
        await OpenAsync();
        Page.Request += (_, request) => asked.Add(request);
        await Page.Mouse.MoveAsync(8, 700);
        Assert.Empty(asked);

        await Page.RunAndWaitForRequestAsync(() => Box.HoverAsync(), "**/Search/Destinations/phoenix-2/en-US/*");
        Assert.Equal(2, asked.Count(request => request.Url.Contains("/Search/")));
        await Box.ClickAsync();
        await Box.FillAsync(" ");
        await FramesAsync(5);
        Assert.Equal(2, asked.Count(request => request.Url.Contains("/Search/")));
        var people = await Page.RunAndWaitForRequestAsync(() => TypeAsync("twis"), "**/Search/People/phoenix-2");
        Assert.Equal("/Search/Elsewhere/phoenix-2", new Uri(Assert.Single(asked, request => request.Url.Contains("/Search/Elsewhere/")).Url).PathAndQuery);

        Assert.Equal(("POST", "name=twis"), (people.Method, people.PostData));
        Assert.DoesNotContain(asked, request => request.Url.Contains("twis"));
    }

    [Fact]
    [Trait("Verifies", "NAV-006")]
    [Trait("Verifies", "NAV-026")]
    [Trait("Verifies", "SEARCH-015")]
    [Trait("Verifies", "SEARCH-017")]
    public async Task ThePageAnswersWithItsLineAndLightsUpWhereItLives()
    {
        await OpenAsync();
        await TypeAsync("pumb");

        Assert.Equal(["PUMBILITY"], await WordsOf(Marked));
        await Expect(Marked.Locator("[data-part=line]")).ToHaveTextAsync("What to play next to raise your PUMBILITY");
        await Expect(Marked.Locator("kbd")).ToBeVisibleAsync();
        Assert.Equal(["PUMBILITY Calculator", "PUMBILITY Breakdown"],
            await WordsOf(Page.GetByRole(AriaRole.Group, new PageGetByRoleOptions { Name = "Pages" })));
        Assert.Equal(["pumbility-calculator", "pumbility", "pumbility-pumbility-breakdown"],
            await Lit.EvaluateAllAsync<string[]>("all => all.map(entry => entry.dataset.entry)"));
        await Expect(Panel.Locator("[data-entry=rivals]")).ToHaveCSSAsync("opacity", "0.32");

        await TypeAsync("d22");
        Assert.Equal(["tier-lists"], await Lit.EvaluateAllAsync<string[]>("all => all.map(entry => entry.dataset.entry)"));

        await TypeAsync("canada");
        Assert.Equal(["community:Canada"], await Lit.EvaluateAllAsync<string[]>("all => all.map(entry => entry.dataset.entry)"));

        await Surface.Locator("[data-panel=empty]").ClickAsync();
        await Expect(Lit).ToHaveCountAsync(0);
        await Expect(Panel.Locator("[data-entry=rivals]")).ToHaveCSSAsync("opacity", "1");

        await TypeAsync("clear");
        await Expect(Rows.Locator("[data-part=word]").First).ToHaveTextAsync("clear rate");
        await TypeAsync("friday");
        Assert.Equal(["Friday Bracket"], await WordsOf(Marked));
        await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Tournament/77777777-7777-7777-7777-777777777777/Qualifiers");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-017")]
    [Trait("Verifies", "SIGNIN-008")]
    public async Task AVisitorFindsAPageThatNeedsAnAccountAndItLeadsThereAfterSigningIn()
    {
        await OpenAsync($"{Here}&who=visitor");
        await TypeAsync("personalized breakdown");

        await Expect(Marked).ToHaveAttributeAsync("data-id", "tier-lists-personalized-breakdown");
        await Expect(Marked.Locator(".sh-where")).ToHaveTextAsync("Sign in");
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/Login?returnUrl=%2FTierLists%2FDouble%2F18%2FBreakdown");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-019")]
    [Trait("Verifies", "SEARCH-020")]
    [Trait("Verifies", "SEARCH-026")]
    public async Task ASongIsOneRowWithTheBallsNearestYourLevelAndABallOpensItsChart()
    {
        await OpenAsync();
        await TypeAsync("paradoxx s24");
        Assert.Equal(["PARADOXX - SHORT CUT -"], await WordsOf(Marked));
        Assert.Equal(["S24"], await BallsAsync(Marked, "[data-on]"));
        await Expect(Rows.Nth(1).Locator("[data-part=without]")).ToHaveTextAsync("No S24");

        await TypeAsync("s26");
        await Expect(Panel.Locator("[data-part=all]")).ToHaveAttributeAsync("href", "/Charts?Type=Single&LevelMin=26&LevelMax=26");

        await TypeAsync("gargoyle");
        Assert.Equal(["S22", "D20", "D23"], await BallsAsync(Marked));
        await Expect(Marked.Locator("[data-part=more]")).ToHaveTextAsync("+5");
        await Expect(Marked.Locator("kbd")).ToBeHiddenAsync();
        Assert.Equal(["Gargoyle - FULL SONG -"], await WordsOf(Page.GetByRole(AriaRole.Group, new PageGetByRoleOptions { Name = "Charts", Exact = true })));
        await Marked.Locator(".sh-ball").Nth(1).ClickAsync();

        await ExpectAddressAsync("/Charts/phoenix-2/gargoyle/d20");
    }

    [Theory]
    [InlineData("gargoyle", false, "/Songs/gargoyle")]
    [InlineData("gargoyle s22", false, "/Charts/phoenix-2/gargoyle/s22")]
    [InlineData("gargoyle s22", true, "/Songs/gargoyle")]
    [Trait("Verifies", "SEARCH-026")]
    public async Task ASongOpensItsPageAndEnterOnALevelThatWasTypedOpensThatChart(string typed, bool byItsName, string address)
    {
        await OpenAsync();
        await TypeAsync(typed);
        if (byItsName) await Marked.Locator("[data-part=name]").ClickAsync();
        else await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync(address);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-019")]
    [Trait("Verifies", "HMLIST-010")]
    public async Task ABallGlowsAsItIsToldAndAChartThatHasNoneIsWrittenOut()
    {
        await OpenAsync("/Titles");
        await Page.RouteAsync("**/Search/Songs/**", route => route.FulfillAsync(new RouteFulfillOptions
        {
            ContentType = "application/json",
            Body = """[{"name":"Example Song","korean":null,"artist":"Nobody","picture":"https://piu.test/song.png","to":"/Charts/phoenix-2/example-song","charts":"s20 s21:s21:rare d22:d22:held"}]"""
        }));
        await TypeAsync("example song");
        Assert.Equal(["S20", "S21", "D22"], await BallsAsync(Marked));
        Assert.Equal(["", "rare", "held"], await Marked.Locator(".sh-ball img").EvaluateAllAsync<string[]>("balls => balls.map(ball => ball.dataset.glow ?? '')"));

        await Page.RouteAsync("**/Search/Songs/**", route => route.FulfillAsync(new RouteFulfillOptions
        {
            ContentType = "application/json",
            Body = """[{"name":"Old Example","korean":null,"artist":"Nobody","picture":"https://piu.test/old.png","to":"/Charts/infinity/old-example","charts":"s6:crazy-6 hd10 sp4 coop20"}]"""
        }));
        await Page.GotoAsync("/Titles?mix=infinity");
        await TypeAsync("old example");

        Assert.Equal(["SP4"], await BallsAsync(Marked));
        Assert.Equal(["CRAZY 6", "HD10", "COOP20"], await Marked.Locator(".sh-ball > :not([data-instead], img)").AllTextContentsAsync());
        await Marked.GetByText("CRAZY 6").ClickAsync();

        await ExpectAddressAsync("/Charts/infinity/old-example/crazy-6");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-015")]
    [Trait("Verifies", "SEARCH-022")]
    public async Task PeopleComeLastMoveNothingAndSayWhoTheyAreToYou()
    {
        var letThemCome = await TypeWhilePlayersAreOnTheirWayAsync(Engine.Chrome, Rival, SomebodyInYourCommunity, WithoutAFlag);
        await Expect(Panel.Locator("[data-panel=found] .sh-wait")).ToBeVisibleAsync();
        await Panel.EvaluateAsync("panel => Promise.all(panel.getAnimations().map(opening => opening.finished))").WaitAsync(StorybookFixture.LongerThanItEverTakes);
        var before = await Rows.First.BoundingBoxAsync();
        await Page.Keyboard.PressAsync("ArrowRight");

        letThemCome();

        var person = Rows.Nth(1);
        await Expect(person).ToContainTextAsync("TWISTR");
        await Expect(person.Locator(".sh-mark")).ToHaveTextAsync("Rival");
        await Expect(person.Locator("[data-part=tag]")).ToHaveTextAsync("#0212");
        var after = await Rows.First.BoundingBoxAsync();
        AssertSamePlaces([before!.X, before.Y, before.Height], [after!.X, after.Y, after.Height]);
        Assert.Equal(["Twist of Fate (feat. Ruriling)"], await WordsOf(Marked));
        await Expect(Marked.Locator("[data-on]")).ToHaveCountAsync(1);
        await Expect(person.Locator("[data-part=link]")).ToHaveTextAsync("TWISTR, Brazil");
        await Expect(Rows.Nth(3).Locator("[data-part=link]")).ToHaveTextAsync("PlayerTwo");
        await Expect(Rows.Nth(3).Locator(".flag")).ToHaveCountAsync(0);
        await ExpectAnIconAloneAsync(Rows.Nth(2).Locator(".sh-mark"), "In your community");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Player/7");

        People = $"[{Rival}]";
        await Page.CloseAsync();
        await OpenAsync(width: 390);
        await Menu.TapAsync();
        await TypeOnceTheOtherMixesAreThereAsync("twis");
        await ExpectAnIconAloneAsync(Rows.Last.Locator(".sh-mark"), "Rival");
        return;

        static async Task ExpectAnIconAloneAsync(ILocator mark, string words)
        {
            await Expect(mark.Locator("svg")).ToBeVisibleAsync();
            await Expect(mark).ToHaveTextAsync(words);
            Assert.InRange((await mark.BoundingBoxAsync())!.Width, 14, 22);
        }
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "SEARCH-015")]
    [Trait("Verifies", "SEARCH-025")]
    [Trait("Verifies", "SEARCH-026")]
    public async Task ARowThatHasTheFocusKeepsItWhenPlayersArriveAndEnterOpensIt(Engine engine)
    {
        var letThemCome = await TypeWhilePlayersAreOnTheirWayAsync(engine);
        await Page.Keyboard.PressAsync("Tab");
        await Expect(Rows.First).ToBeFocusedAsync();

        letThemCome();
        await Expect(Rows).ToHaveCountAsync(2);

        await Expect(Rows.First).ToBeFocusedAsync();
        Assert.Equal(["1 of 2", "2 of 2"], await Rows.EvaluateAllAsync<string[]>(
            "rows => rows.map(row => `${row.getAttribute('aria-posinset')} of ${row.getAttribute('aria-setsize')}`)"));
        await Expect(Marked).ToHaveIdAsync((await Box.GetAttributeAsync("aria-activedescendant"))!);
        await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Songs/twist-of-fate-feat-ruriling");

        await Page.CloseAsync();
        letThemCome = await TypeWhilePlayersAreOnTheirWayAsync(engine);
        await Rows.First.Locator("[data-part=name]").HoverAsync();
        await Page.Mouse.DownAsync();
        letThemCome();
        await Expect(Rows).ToHaveCountAsync(2);
        await Page.Mouse.UpAsync();
        await ExpectAddressAsync("/Songs/twist-of-fate-feat-ruriling");
    }

    private async Task<Action> TypeWhilePlayersAreOnTheirWayAsync(Engine engine, params string[] players)
    {
        var mayCome = new TaskCompletionSource();
        await OpenAsync(engine: engine);
        await Page.RouteAsync("**/Search/People/**", async route =>
        {
            await mayCome.Task;
            await route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = $"[{string.Join(',', players.DefaultIfEmpty(Rival))}]" });
        });
        await TypeOnceTheOtherMixesAreThereAsync("twis");
        await Expect(Rows).ToHaveCountAsync(1);
        return mayCome.SetResult;
    }

    private async Task TypeOnceTheOtherMixesAreThereAsync(string text)
    {
        await Box.ClickAsync();
        await Box.FillAsync("adios");
        await Expect(Panel.GetByText("Nothing on Phoenix 2")).ToBeVisibleAsync();
        await Box.FillAsync(text);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-022")]
    public async Task WithoutTheServerOnlyPlayersAreMissing()
    {
        People = "";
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
        People = $"[{PersonNamed("<img src=x onerror=alert(1)>", "<b>")}]";
        await OpenAsync();
        await TypeAsync("zzqqxx");

        await Expect(Rows).ToHaveCountAsync(1);

        Assert.Equal(["<img src=x onerror=alert(1)>"], await WordsOf(Rows));
        Assert.Equal(["<b>"], await WordsOf(Rows, "[data-part=tag]"));
        await Expect(Rows.Locator("img")).ToHaveCountAsync(2);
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
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Panel).ToBeVisibleAsync();

        await TypeAsync("phoenix");
        await Expect(Marked.Locator("[data-part=name]")).ToHaveTextAsync("Phoenix");
        await Page.Keyboard.PressAsync("ArrowUp");
        Assert.Equal(["Switch to Phoenix"], await WordsOf(Marked));
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync($"/Mix/Set?mix=Phoenix&redirectUrl={HttpUtility.UrlEncode(Here).Replace("%2f", "%2F").Replace("%3f", "%3F").Replace("%3d", "%3D")}&stay=true");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-014")]
    [Trait("Verifies", "SEARCH-024")]
    public async Task NothingByThatNameGetsTheClosestOrPagesToStartWith()
    {
        await OpenAsync();
        await Menu.ClickAsync();
        await Panel.Locator("[data-panel=level]").ClickAsync();
        await Expect(Box).ToHaveValueAsync("D22");
        await Expect(Box).ToBeFocusedAsync();
        await Expect(Marked).ToContainTextAsync("Doubles 22");

        await TypeAsync("gargoil");
        await Expect(Panel.Locator("[data-panel=nothing]")).ToHaveTextAsync("Nothing is called “gargoil”, on any mix Closest:");
        Assert.Equal(["Gargoyle", "Gargoyle - FULL SONG -"], await WordsOf(Rows));

        await TypeAsync("zzqqxx");
        await Expect(Panel.Locator("[data-panel=nothing]")).ToHaveTextAsync("Nothing is called “zzqqxx”, on any mix");
        Assert.Equal(["Import Scores", "PUMBILITY", "Tier Lists", "Weekly Charts"], await WordsOf(Rows));
        Assert.Equal(["Import Scores"], await WordsOf(Marked));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "SEARCH-025")]
    public async Task TheKeysMoveOneMarkThroughRowsAndBallsAndGoRound(Engine engine)
    {
        await OpenAsync(engine: engine);
        await TypeAsync("gargoyle");
        await Expect(Rows).ToHaveCountAsync(2);

        await Box.EvaluateAsync("box => box.setSelectionRange(7, 7)");
        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(Marked.Locator("[data-on]")).ToHaveCountAsync(0);
        await Page.Keyboard.PressAsync("ArrowRight");
        Assert.Equal(["S22"], await BallsAsync(Marked, "[data-on]"));

        await Page.Keyboard.PressAsync("ArrowUp");
        Assert.Equal(["Gargoyle - FULL SONG -"], await WordsOf(Marked));
        await Page.Keyboard.PressAsync("ArrowDown");
        Assert.Equal(["Gargoyle"], await WordsOf(Marked));
        await Page.Keyboard.PressAsync("ArrowLeft");
        Assert.Equal(["D23"], await BallsAsync(Marked, "[data-on]"));
        foreach (var ball in new[] { "S22", "D20" })
        {
            await Page.Keyboard.PressAsync("ArrowRight");
            Assert.Equal([ball], await BallsAsync(Marked, "[data-on]"));
        }

        await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Charts/phoenix-2/gargoyle/d20");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "SEARCH-025")]
    public async Task AKeyThatStillPutsALetterTogetherTakesNoRowAndAnEnterInTheMiddleOfAWordDoes(Engine engine)
    {
        const string press = """
            (box, [key, keyCode]) => box.dispatchEvent(new KeyboardEvent('keydown', { key, keyCode: Number(keyCode), isComposing: true, bubbles: true, cancelable: true }))
            """;
        await OpenAsync(engine: engine, width: 390);
        await Menu.TapAsync();
        await Page.EvaluateAsync("document.addEventListener('keydown', key => sessionStorage.setItem('sent', `${key.key} ${key.keyCode} ${key.isComposing}`), true)");
        var keyboard = await Page.Context.NewCDPSessionAsync(Page);
        await keyboard.SendAsync("Input.imeSetComposition", new Dictionary<string, object> { ["text"] = "d22", ["selectionStart"] = 3, ["selectionEnd"] = 3 });
        await Expect(Marked).ToContainTextAsync("Doubles 22");

        await Box.EvaluateAsync(press, new[] { "Enter", "229" });
        await Box.EvaluateAsync(press, new[] { "ArrowDown", "229" });
        Assert.Equal(["Doubles 22"], await WordsOf(Marked));
        await ExpectAddressAsync(Here);

        await keyboard.SendAsync("Input.dispatchKeyEvent", new Dictionary<string, object> { ["type"] = "rawKeyDown", ["key"] = "Enter", ["code"] = "Enter", ["windowsVirtualKeyCode"] = 13 });
        await ExpectAddressAsync("/TierLists/Double/22");
        Assert.Equal("Enter 13 true", await Page.EvaluateAsync<string>("sessionStorage.getItem('sent')"));
    }

    [Fact]
    [Trait("Verifies", "NAV-025")]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ABrowserThatKnowsNoPopoverShowsThePageAndMenuStillWorks()
    {
        await OpenWithoutPopoversAsync(HereAlone, Engine.Chrome, 390);

        await ExpectClosedAsync();
        await Expect(Mixes).ToBeHiddenAsync();
        await Page.Locator("#own").ClickAsync();
        await Expect(Page.Locator("#own")).ToBeFocusedAsync();
        await Menu.ClickAsync();
        await ExpectOpenAsync();
        await Menu.ClickAsync();
        await ExpectClosedAsync();
        await Menu.ClickAsync();
        await TypeAsync("gargoyle");
        await Menu.ClickAsync();
        await ExpectClosedAsync();
        await ExpectEndedAsync("how=answers&asked=short&screen=phone");
        await Menu.ClickAsync();
        await TypeAsync("d22");
        await LetTheCountThroughAsync();
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/TierLists/Double/22");
        await ExpectEndedAsync("how=answers&asked=short&screen=phone", "how=taken&asked=short&screen=phone");
        ForgiveTheLibrary();
    }

    [Theory]
    [Trait("Verifies", "NAV-025")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ADialogOfThePageThatOpensClosesThePanelAndHasTheCursor(Engine engine)
    {
        await OpenAsync(engine: engine, width: 390);
        await Menu.ClickAsync();
        await TypeAsync("gar");

        await Page.EvaluateAsync("""
            () => {
                document.querySelector('main').insertAdjacentHTML('beforeend', '<dialog class="piu-dialog" id="news"><div class="head"><h2 class="piu-h2" tabindex="-1">News</h2></div></dialog>');
                document.querySelector('#news').showModal();
            }
            """);

        await ExpectClosedAsync();
        await Expect(Page.Locator("#news .piu-h2")).ToBeFocusedAsync();
        await Page.EvaluateAsync("history.back()");
        await Expect(Page.Locator("#news")).ToBeHiddenAsync();
        await ExpectAddressAsync(Here);
    }

    [Fact]
    [Trait("Verifies", "NAV-025")]
    public async Task AnAnnouncementThatOpensByItselfClosesThePanel()
    {
        await OpenAsync();
        await Menu.ClickAsync();
        await TypeAsync("gar");

        await Page.EvaluateAsync("""
            () => {
                document.querySelector('main').insertAdjacentHTML('beforeend', '<div class="mud-dialog-container" tabindex="-1"><button type="button" id="got-it">Got it</button></div>');
                document.querySelector('#got-it').focus();
            }
            """);

        await ExpectClosedAsync();
        await Expect(Page.Locator("#got-it")).ToBeFocusedAsync();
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

        await ExpectAddressAsync("/Songs/gargoyle-full-song");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-025")]
    public async Task AScreenReaderHearsASearchWithAListHowManyRowsAndWhichIsMarked()
    {
        await OpenAsync();
        await TypeAsync("gargoyle");
        await Expect(Rows).ToHaveCountAsync(2);

        await Expect(Page.GetByRole(AriaRole.Combobox, new PageGetByRoleOptions { Name = "Find a page, chart or player" })).ToBeFocusedAsync();
        await Expect(Page.Locator($"#{await Box.GetAttributeAsync("aria-controls")}")).ToHaveRoleAsync(AriaRole.Listbox);
        Assert.Equal(["1 of 2", "2 of 2"], await Rows.EvaluateAllAsync<string[]>(
            "rows => rows.map(row => `${row.getAttribute('aria-posinset')} of ${row.getAttribute('aria-setsize')}`)"));
        await Expect(Marked).ToHaveIdAsync((await Box.GetAttributeAsync("aria-activedescendant"))!);

        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(Marked.Locator("[data-on]")).ToHaveIdAsync((await Box.GetAttributeAsync("aria-activedescendant"))!);
        await Expect(Marked.Locator("[data-on]")).ToHaveAccessibleNameAsync("Single 22");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-025")]
    public async Task TabGoesFromTheBoxToTheRowsAndThenToTheMenu()
    {
        await OpenAsync();
        await TypeAsync("gargoyle");
        await Expect(Rows).ToHaveCountAsync(2);

        await Page.Keyboard.PressAsync("Tab");
        await Expect(Rows.First).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(Rows.Nth(1)).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Tab");
        await Expect(Panel.Locator("[data-entry=tier-lists]")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Shift+Tab");
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/Songs/gargoyle-full-song");
    }

    [Fact]
    [Trait("Verifies", "NAV-010")]
    [Trait("Verifies", "NAV-027")]
    public async Task ALightRunsFromThePressUntilTheNextPageIsThereAndNotForANewTabOrADownload()
    {
        const string bar = "document.querySelector('[data-panel=bar]')";
        await OpenAsync();
        await Menu.ClickAsync();
        await Page.Context.RouteAsync("https://discord.gg/**", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/html", Body = "Discord" }));
        var tab = await Page.Context.RunAndWaitForPageAsync(() => Panel.Locator("[data-entry=discord]").ClickAsync());
        await tab.CloseAsync();
        await Page.RunAndWaitForDownloadAsync(() => Page.Locator("#file").ClickAsync());
        await ExpectAddressAsync(Here);
        await Page.EvaluateAsync("document.getElementById('here').click()");
        await Expect(Page.Locator("[data-leaving]")).ToHaveCountAsync(0);

        Assert.True(await Page.EvaluateAsync<bool>($$"""() => { document.getElementById('link').click(); return 'leaving' in {{bar}}.dataset; }"""));

        await ExpectAddressAsync("/TierLists/Single/21");
        Assert.False(await Page.EvaluateAsync<bool>($"'leaving' in {bar}.dataset"));
    }

    [Fact]
    [Trait("Verifies", "PAGE-010")]
    public async Task ThePagesOwnButtonOpensThePanelAndTheImportsDotIsOnYourFace()
    {
        await OpenAsync();
        await Page.Locator("#find").ClickAsync();
        await ExpectOpenAsync();

        await Page.EvaluateAsync("shell.setImportPulse(true)");
        await Expect(Page.Locator("[data-panel=importing]")).ToBeVisibleAsync();
        await Page.EvaluateAsync("shell.setImportPulse(false)");
        await Expect(Page.Locator("[data-panel=importing]")).ToBeHiddenAsync();
    }
}
