using System.Text.RegularExpressions;
using System.Web;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

public sealed class PanelTests(StorybookFixture storybook) : PanelTestBase(storybook)
{
    private static readonly string Rival = PersonNamed("TWISTR", "#0212", "rival");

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
    }

    [Fact]
    [Trait("Verifies", "NAV-025")]
    public async Task ASlashInATextBoxIsASlash()
    {
        await OpenAsync();
        await Page.Locator("#own").FocusAsync();

        await Page.Keyboard.TypeAsync("a/b");

        await Expect(Page.Locator("#own")).ToHaveValueAsync("a/b");
        await ExpectClosedAsync();
    }

    [Fact]
    [Trait("Verifies", "NAV-025")]
    public async Task EscapeEmptiesTheBoxBeforeItCloses()
    {
        await OpenAsync();
        await TypeAsync("pumb");

        await Page.Keyboard.PressAsync("Escape");
        await ExpectOpenAsync();
        await Expect(Panel.Locator("[data-panel=start]")).ToBeVisibleAsync();

        await Page.Keyboard.PressAsync("Escape");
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

        await Page.Locator("[data-panel=face]").ClickAsync();
        await Expect(Page.Locator(own)).ToBeVisibleAsync();
        await ExpectClosedAsync();

        await Mix.ClickAsync();
        await Expect(Mixes).ToBeVisibleAsync();
        await Expect(Page.Locator(own)).ToBeHiddenAsync();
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
        await Expect(Panel).ToHaveCSSAsync("opacity", "1");
        await Panel.GetByText("Overview").ClickAsync(new LocatorClickOptions { Force = true });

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
    [InlineData(Engine.Chrome, 1280)]
    [InlineData(Engine.Safari, 1280)]
    [InlineData(Engine.Chrome, 390)]
    [InlineData(Engine.Safari, 390)]
    [Trait("Verifies", "NAV-025")]
    public async Task APanelOpenedBeforeTheScriptIsThereIsSetUpWhenItStarts(Engine engine, int width)
    {
        var mayCome = new TaskCompletionSource();
        await OpenAsync(engine: engine, width: width);
        await Page.RouteAsync(new Regex("shell-panel.*js$", RegexOptions.None, TimeSpan.FromSeconds(1)), async route =>
        {
            await mayCome.Task;
            await route.ContinueAsync();
        });
        await Page.GotoAsync(Here, new PageGotoOptions { WaitUntil = WaitUntilState.Commit });
        await Menu.EvaluateAsync("menu => menu.click()");
        await Expect(Panel).ToBeVisibleAsync();
        await Expect(Marked).ToHaveCountAsync(0);
        if (width < 960) await Expect(Box).ToBeFocusedAsync();

        mayCome.SetResult();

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
        var people = await Page.RunAndWaitForRequestAsync(() => TypeAsync("twis"), "**/Search/People/phoenix-2");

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
    }

    [Fact]
    [Trait("Verifies", "SEARCH-017")]
    [Trait("Verifies", "NAV-006")]
    public async Task ATournamentIsFoundByItsNameAndAWordThatFoundAPageStandsBesideIt()
    {
        await OpenAsync();
        await TypeAsync("friday");
        Assert.Equal(["Friday Bracket"], await WordsOf(Marked));
        await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Tournament/77777777-7777-7777-7777-777777777777/Qualifiers");

        await Page.GotoAsync(Here);
        await TypeAsync("planner");
        await Expect(Page.Locator("[data-id=march-of-murlocs-planner]")).ToHaveAttributeAsync("data-answer", "");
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
        await Page.Keyboard.PressAsync("Enter");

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
        Assert.Equal(["Gargoyle - FULL SONG -"], await WordsOf(Page.GetByRole(AriaRole.Group, new PageGetByRoleOptions { Name = "Charts", Exact = true })));
        await Marked.Locator(".sh-ball").Nth(1).ClickAsync();

        await ExpectAddressAsync("/Charts/phoenix-2/gargoyle/d20");
    }

    [Theory]
    [Trait("Verifies", "HMLIST-010")]
    [Trait("Verifies", "HMLIST-011")]
    [InlineData("/Titles", new[] { "", "rare", "held" }, new[] { 0, 3, 3 })]
    [InlineData("/Titles?visitor", new[] { "", "rare", "held" }, new[] { 0, 3, 3 })]
    [InlineData("/Titles?unlit", new[] { "", "", "" }, new[] { 0, 0, 0 })]
    public async Task ABallGlowsUnlessThePlayerSwitchedItOff(string address, string[] glows, int[] shadows)
    {
        await OpenAsync(address);
        await Page.RouteAsync("**/Search/Songs/**", route => route.FulfillAsync(new RouteFulfillOptions
        {
            ContentType = "application/json",
            Body = """[{"name":"Example Song","korean":null,"artist":"Nobody","picture":"https://piu.test/song.png","to":"/Charts/phoenix-2/example-song","charts":"s20 s21:s21:rare d22:d22:held"}]"""
        }));
        await TypeAsync("example song");

        Assert.Equal(["S20", "S21", "D22"], await BallsAsync(Marked));
        Assert.Equal(glows, await Marked.Locator(".sh-ball img").EvaluateAllAsync<string[]>("balls => balls.map(ball => ball.dataset.glow ?? '')"));
        Assert.Equal(shadows, await Marked.Locator(".sh-ball img").EvaluateAllAsync<int[]>("balls => balls.map(ball => (getComputedStyle(ball).filter.match(/drop-shadow/g) ?? []).length)"));
        Assert.Equal(glows[1].Length > 0, (await Marked.Locator(".sh-ball").Nth(1).InnerHTMLAsync()).Contains("Almost nobody holds this", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-019")]
    public async Task AChartThatHasNoBallIsWrittenOut()
    {
        await OpenAsync("/Titles?mix=infinity");
        await Page.RouteAsync("**/Search/Songs/**", route => route.FulfillAsync(new RouteFulfillOptions
        {
            ContentType = "application/json",
            Body = """[{"name":"Old Example","korean":null,"artist":"Nobody","picture":"https://piu.test/old.png","to":"/Charts/infinity/old-example","charts":"s6:crazy-6 hd10 sp4 coop20"}]"""
        }));
        await TypeAsync("old example");

        Assert.Equal(["SP4"], await BallsAsync(Marked));
        Assert.Equal(["CRAZY 6", "HD10", "COOP20"], await Marked.Locator(".sh-ball > :not([data-instead], img)").AllTextContentsAsync());
        await Marked.GetByText("CRAZY 6").ClickAsync();

        await ExpectAddressAsync("/Charts/infinity/old-example/crazy-6");
    }

    [Theory]
    [InlineData(Engine.Chrome, 1280)]
    [InlineData(Engine.Safari, 1280)]
    [InlineData(Engine.Chrome, 390)]
    [InlineData(Engine.Safari, 390)]
    [Trait("Verifies", "GAMELIB-002")]
    public async Task APictureThatDoesNotComeIsSaidInWordsMovesNothingAndIsAskedForAgain(Engine engine, int width)
    {
        const string places = """
            rows => rows.flatMap(row => [...row.querySelectorAll('.sh-slot, .sh-title, .sh-where, .sh-ball')])
                .flatMap(part => { const at = part.getBoundingClientRect(); return [at.x, at.y, at.width, at.height]; })
            """;
        var pictures = new Regex("^https://(piuimages|piu[.]test)", RegexOptions.None, TimeSpan.FromSeconds(1));
        People = $"[{Rival}]";
        await OpenAsync(engine: engine, width: width);
        var shown = Rows.Locator(":is(img.piu-bubble, img.piu-jacket, .piu-face > img):visible");
        var instead = Rows.Locator("[data-instead]:visible");
        await Page.RouteAsync(pictures, route => route.FulfillAsync(new RouteFulfillOptions { Status = 404 }));
        await Menu.ClickAsync();
        await TypeAsync("gargoyle");
        await Expect(shown).ToHaveCountAsync(0);
        Assert.Equal(["S22", "D20", "D23", "S21", "S23", "D22"], await instead.Locator("b").AllTextContentsAsync());
        var withoutPictures = await Rows.EvaluateAllAsync<double[]>(places);

        await Page.UnrouteAsync(pictures);
        await TypeAsync("gargoyl");
        await TypeAsync("gargoyle");
        await Expect(instead).ToHaveCountAsync(0);
        AssertSamePlaces(withoutPictures, await Rows.EvaluateAllAsync<double[]>(places));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-022")]
    public async Task ANameStandsOverItsFlagWhoseCountryIsReadAloudAndOneWithoutAFlagStandsAlone()
    {
        People = """
            [{"name":"TWISTR","tag":"#0212","mark":null,"picture":"https://piu.test/face.png","country":"Brazil","flag":"https://piu.test/flag.png","to":"/Player/7"},
             {"name":"PlayerTwo","tag":null,"mark":"you","picture":"https://piu.test/face.png","country":null,"flag":null,"to":"/Player/2"}]
            """;
        await OpenAsync();
        await TypeAsync("zzqqxx");
        await Expect(Rows).ToHaveCountAsync(2);

        var name = (await Rows.First.Locator(".name").BoundingBoxAsync())!;
        var flag = (await Rows.First.Locator(".flag").BoundingBoxAsync())!;
        AssertSamePlaces([name.X, name.Y, name.Width, name.Height], [flag.X, flag.Y, flag.Width, flag.Height]);
        await Expect(Rows.First.Locator("[data-part=link]")).ToHaveTextAsync("TWISTR, Brazil");
        await Expect(Rows.Nth(1).Locator("[data-part=link]")).ToHaveTextAsync("PlayerTwo");
        await Expect(Rows.Nth(1).Locator(".flag")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData("en-US", "In your community")]
    [InlineData("ko-KR", "같은 커뮤니티")]
    [InlineData("it-IT", "Nella tua comunità")]
    [Trait("Verifies", "SEARCH-022")]
    public async Task SomebodyFromYourCommunityHasAnIconAndTheirWholeNameOverTheirFlag(string language, string words)
    {
        const string cutOrOutside = """
            row => [...row.querySelectorAll('.name')].filter(name => name.scrollWidth > name.clientWidth)
                .concat([...row.children].filter(each => each.getBoundingClientRect().right > row.getBoundingClientRect().right)).map(each => each.textContent.trim())
            """;
        People = """[{"name":"PlayerSixteen","tag":"#0212","mark":"community","picture":"https://piu.test/face.png","country":"Brazil","flag":"https://piu.test/flag.png","to":"/Player/7"}]""";
        await OpenAsync($"{Here}&language={language}");
        await TypeAsync("zzqqxx");
        var mark = Rows.Locator(".sh-mark");
        await Expect(mark).ToHaveTextAsync(words);

        foreach (var width in new[] { 980, 1100, 1280, 1366 })
        {
            await Page.SetViewportSizeAsync(width, 800);
            Assert.Empty(await Rows.EvaluateAsync<string[]>(cutOrOutside));
            Assert.InRange((await mark.BoundingBoxAsync())!.Width, 14, 22);
        }

        await Expect(mark).ToHaveAttributeAsync("title", words);
    }

    [Fact]
    [Trait("Verifies", "NAV-026")]
    public async Task ASongOfOneLongWordKeepsItsLastLetters()
    {
        await OpenAsync(width: 980);
        await TypeAsync("extravaganza");

        await Expect(Marked).ToContainTextAsync("Extravaganza");
        await ExpectNothingCutOffAsync();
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
        await Page.Keyboard.PressAsync("Enter");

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
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/Community/Leaderboard?CommunityName=Brazil");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-015")]
    [Trait("Verifies", "SEARCH-022")]
    public async Task PeopleComeLastMoveNothingAndSayWhoTheyAreToYou()
    {
        var letThemCome = await TypeWhilePlayersAreOnTheirWayAsync(Engine.Chrome);
        await Expect(Panel.Locator("[data-panel=found] .sh-wait")).ToBeVisibleAsync();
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
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/Player/7");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "SEARCH-015")]
    [Trait("Verifies", "SEARCH-025")]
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
        await ExpectAddressAsync("/Charts/phoenix-2/twist-of-fate-feat-ruriling/s19");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "SEARCH-015")]
    [Trait("Verifies", "SEARCH-026")]
    public async Task APressThatBeganBeforePlayersArrivedOpensItsRow(Engine engine)
    {
        var letThemCome = await TypeWhilePlayersAreOnTheirWayAsync(engine);
        await Rows.First.Locator("[data-part=name]").HoverAsync();
        await Page.Mouse.DownAsync();

        letThemCome();
        await Expect(Rows).ToHaveCountAsync(2);
        await Page.Mouse.UpAsync();

        await ExpectAddressAsync("/Charts/phoenix-2/twist-of-fate-feat-ruriling/s19");
    }

    private async Task<Action> TypeWhilePlayersAreOnTheirWayAsync(Engine engine)
    {
        var mayCome = new TaskCompletionSource();
        await OpenAsync(engine: engine);
        await Page.RouteAsync("**/Search/People/**", async route =>
        {
            await mayCome.Task;
            await route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = $"[{Rival}]" });
        });
        await Box.ClickAsync();
        await Box.FillAsync("twis");
        await Expect(Rows).ToHaveCountAsync(1);
        return mayCome.SetResult;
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
        Assert.Equal(["Phoenix Score Calculator"], await WordsOf(Marked));
        await Page.Keyboard.PressAsync("ArrowUp");
        Assert.Equal(["Switch to Phoenix"], await WordsOf(Marked));
        await Page.Keyboard.PressAsync("Enter");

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

        await Panel.Locator("[data-panel=level]").ClickAsync();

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

    [Fact]
    [Trait("Verifies", "SEARCH-025")]
    public async Task RightRunsToTheEndOfWhatIsTypedBeforeItReachesTheBalls()
    {
        await OpenAsync();
        await TypeAsync("gargoyle");
        await Box.EvaluateAsync("box => box.setSelectionRange(7, 7)");

        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(Marked.Locator("[data-on]")).ToHaveCountAsync(0);
        await Page.Keyboard.PressAsync("ArrowRight");

        Assert.Equal(["S22"], await BallsAsync(Marked, "[data-on]"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "SEARCH-025")]
    public async Task AKeyThatStillPutsALetterTogetherTakesNoRowAndAnEnterInTheMiddleOfAWordDoes(Engine engine)
    {
        const string press = """
            (box, [key, keyCode]) => box.dispatchEvent(new KeyboardEvent('keydown', { key, keyCode: Number(keyCode), isComposing: true, bubbles: true, cancelable: true }))
            """;
        await OpenAsync(engine: engine);
        await TypeAsync("d22");

        await Box.EvaluateAsync(press, new[] { "Enter", "229" });
        await Box.EvaluateAsync(press, new[] { "ArrowDown", "229" });
        Assert.Equal(["Doubles 22"], await WordsOf(Marked));
        await ExpectAddressAsync(Here);

        await Box.EvaluateAsync(press, new[] { "Enter", "13" });
        await ExpectAddressAsync("/TierLists/Double/22");
    }

    [Theory]
    [InlineData(Engine.Chrome, 1280)]
    [InlineData(Engine.Chrome, 390)]
    [InlineData(Engine.Safari, 1280)]
    [InlineData(Engine.Safari, 390)]
    [Trait("Verifies", "NAV-025")]
    public async Task ABrowserThatKnowsNoPopoverShowsThePageAndMenuStillWorks(Engine engine, int width)
    {
        await OpenWithoutPopoversAsync(Here, engine, width);

        await ExpectClosedAsync();
        await Expect(Mixes).ToBeHiddenAsync();
        await Page.Locator("#own").ClickAsync();
        await Expect(Page.Locator("#own")).ToBeFocusedAsync();
        await Menu.ClickAsync();
        await ExpectOpenAsync();
        await Menu.ClickAsync();
        await ExpectClosedAsync();
        await Menu.ClickAsync();
        await TypeAsync("d22");
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/TierLists/Double/22");
        ForgiveTheLibrary();
    }

    [Theory]
    [InlineData(Engine.Chrome, 1280)]
    [InlineData(Engine.Chrome, 390)]
    [InlineData(Engine.Safari, 1280)]
    [InlineData(Engine.Safari, 390)]
    [Trait("Verifies", "NAV-025")]
    public async Task ADialogOfThePageThatOpensClosesThePanelAndHasTheCursor(Engine engine, int width)
    {
        await OpenAsync(engine: engine, width: width);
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
        await Page.Locator("#here").ClickAsync();
        await Menu.ClickAsync();
        Assert.False(await Page.EvaluateAsync<bool>($"'leaving' in {bar}.dataset"));

        var light = await Page.EvaluateAsync<string[]>($$"""
            () => {
                document.getElementById('link').click();
                const light = getComputedStyle({{bar}}.querySelector('.sh-light'));
                return [String('leaving' in {{bar}}.dataset), light.transitionDuration, light.scale];
            }
            """);

        Assert.Equal(["true", lasts, atFirst], light);
        await ExpectAddressAsync("/TierLists/Single/21");
        Assert.False(await Page.EvaluateAsync<bool>($"'leaving' in {bar}.dataset"));
    }

    [Fact]
    [Trait("Verifies", "NAV-010")]
    [Trait("Verifies", "NAV-027")]
    public async Task ANewTabAndADownloadLeaveThePageAndTheLightAlone()
    {
        await OpenAsync();
        await Menu.ClickAsync();
        await Page.Context.RouteAsync("https://discord.gg/**", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/html", Body = "Discord" }));

        var tab = await Page.Context.RunAndWaitForPageAsync(() => Panel.Locator("[data-entry=discord]").ClickAsync());

        await tab.CloseAsync();
        await Page.RunAndWaitForDownloadAsync(() => Page.Locator("#file").ClickAsync());
        await ExpectAddressAsync(Here);
        await Expect(Page.Locator("[data-leaving]")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(1280)]
    [InlineData(390)]
    [Trait("Verifies", "PAGE-010")]
    public async Task ThePagesOwnButtonOpensThePanelAndTheImportsDotIsOnYourFace(int width)
    {
        await OpenAsync(width: width);
        await Page.Locator("#find").ClickAsync();
        await ExpectOpenAsync();

        await Page.EvaluateAsync("shell.setImportPulse(true)");
        await Expect(Page.Locator("[data-panel=importing]")).ToBeVisibleAsync();
        await Page.EvaluateAsync("shell.setImportPulse(false)");
        await Expect(Page.Locator("[data-panel=importing]")).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData(960, true)]
    [InlineData(959, false)]
    [Trait("Verifies", "NAV-001")]
    [Trait("Verifies", "CURMIX-001")]
    public async Task TheBarHoldsMenuAndTheSearchOrTheSlotsStandAtTheFoot(int width, bool isWide)
    {
        await OpenAsync(width: width);

        foreach (var each in new[] { "[data-panel=bar]", ".sh-wordmark", "[data-panel=mix]", "[data-panel=mix] img", "[data-panel=face]" })
            await Expect(Page.Locator(each)).ToBeVisibleAsync();
        await Expect(Page.Locator("[data-panel=menu]")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Visible = isWide });
        await Expect(Page.Locator("[data-panel=bar] [data-panel=box] input")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Visible = isWide });
        await Expect(Page.Locator("[data-panel=slots]")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Visible = !isWide });
        await Expect(Mix.Locator(".sh-mix-name")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Visible = !isWide });
    }

    [Theory]
    [InlineData(980)]
    [InlineData(1100)]
    [InlineData(1280)]
    [InlineData(1366)]
    [Trait("Verifies", "NAV-001")]
    public async Task TheNameStandsFirstThenMenuAndNothingInTheBarMovesWhenThePanelOpens(int width)
    {
        const string places = """
            () => ['.sh-wordmark', '[data-panel=menu]', '[data-panel=bar] [data-panel=box]', '[data-panel=face]'].map(each => document.querySelector(each).getBoundingClientRect().left)
            """;
        await OpenAsync(width: width);
        var closed = await Page.EvaluateAsync<double[]>(places);
        Assert.Equal(closed.Order(), closed);
        await Page.Locator(".sh-wordmark").FocusAsync();
        await Page.Keyboard.PressAsync("Tab");
        await Expect(Menu).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Enter");
        await ExpectOpenAsync();

        AssertSamePlaces(closed, await Page.EvaluateAsync<double[]>(places));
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
}
