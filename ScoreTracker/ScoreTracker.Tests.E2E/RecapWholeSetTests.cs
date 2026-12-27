using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class RecapWholeSetTests(E2EAppFixture fixture) : RecapBrowserTestBase(fixture)
{
    private const string TheOpenOne = "[...document.querySelectorAll('.set .st')].findIndex(step => step.matches('.on') && step.style.getPropertyValue('--o') > .97)";
    private const string WhereItSaysYouAre = "Number(document.querySelector('.set .no .p0').textContent) - 1";

    private Guid _companion;
    private string _recap = null!;
    private Guid _stranger;

    protected override async Task SeedAsync()
    {
        _companion = await Fixture.Seed.SeedUserAsync("COMPANION");
        _stranger = await Fixture.Seed.SeedUserAsync("STRANGER", false);
        var crew = await Fixture.Seed.SeedCommunityAsync("Example Crew", "Public", _companion);
        await Fixture.Seed.SeedWhatRecapsShareAsync("""
            {
              "players": 40, "playersOnPhoenix2": 30, "playersOnRise": 4, "playersOfEachType": { "Regular": 6, "Hipster": 5 },
              "playersOfEachKind": { "TheRebuild": 39, "TheDebut": 1 }, "badgeHolders": { "PumpMashter": 12, "LeftItOnRead": 9 },
              "achievementHolders": { "TacoCat": 8, "ACoolMillion": 7, "TheFullReportCard": 1 }
            }
            """);
        _recap = await ARecapOf($$"""
            {
              "facts": [],
              "cover": { "mixes": ["Phoenix2"], "isOnKeyboard": false },
              "goodbye": { "passedCharts": 415 },
              "year": { "what": { "is": "TheRebuild", "wonBack": 199, "better": 66, "byDay": [] }, "players": { "TheRebuild": 39, "TheDebut": 1 }, "known": [] },
              "card": { "proofs": [{ "is": "PerfectGames", "charts": 3 }] },
              "more": { "doors": [
                { "is": "WhereTheTimeWent", "hoursAtTheArcade": 60, "hoursOfSongs": 15, "minutesAtTheArcade": 3600, "minutesOfSongs": 900 },
                { "is": "BlameAndThankThesePeople", "stepArtist": "EXC", "songArtist": "BanYa", "sessions": 9,
                  "stepArtists": [{ "artist": "EXC", "sessions": 7 }], "songArtists": [{ "artist": "BanYa", "sessions": 5 }] }
              ] },
              "theWholeSet": { "yours": 4 },
              "known": ["{{_stranger}}", "{{_companion}}"], "knownFrom": { "{{crew}}": ["{{_stranger}}", "{{_companion}}"] }
            }
            """);
        var player = Guid.Parse(_recap.Split('/')[2]);
        await Fixture.Seed.SeedRecapSummaryAsync(player, """{ "year": "TheRebuild", "badges": ["PumpMashter"], "achievements": { "TacoCat": {}, "ACoolMillion": {} } }""");
        foreach (var other in new[] { _companion, _stranger })
            await Fixture.Seed.SeedRecapAsync(other, """{ "facts": [] }""", """{ "year": "TheRebuild", "badges": ["PumpMashter"] }""");
    }

    private async Task GoToTheSet(int width = 390, int height = 844)
    {
        await Page.GotoAsync("/Privacy");
        await Open(_recap, width, height);
        await GoTo("set");
        await ExpectSlide("set");
        await Page.WaitForFunctionAsync("!document.querySelector('.s.set').matches('.wait, .in')");
        await Page.EvaluateAsync("""
            () => {
                const run = document.querySelector('.set .run');
                run.addEventListener('scroll', () => { window.isMoving = true; });
                run.addEventListener('scrollend', () => { window.isMoving = false; });
            }
            """);
    }

    private Task ExpectOpen(int step)
    {
        return Page.WaitForFunctionAsync(step < 0
            ? $"_ => {TheOpenOne} === -1 && document.querySelector('.set .run').scrollTop < 1 && !document.querySelector('.set .deep')"
            : $"step => !window.isMoving && {TheOpenOne} === step && {WhereItSaysYouAre} === step", step);
    }

    private async Task Press(string key, int step)
    {
        await Page.Keyboard.PressAsync(key);
        await ExpectOpen(step);
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    [Trait("Verifies", "DECK-017")]
    public async Task KeysGoDownTheClimbFirstAndLeaveItOnlyAtItsTop()
    {
        await GoToTheSet();
        await ExpectOpen(-1);

        await Press("ArrowDown", 0);
        await Press("ArrowDown", 1);
        await Press("PageDown", 7);
        await Press("ArrowUp", 6);
        await Press("PageUp", 0);
        await Press("PageUp", -1);
        await Page.Keyboard.PressAsync("ArrowUp");

        await ExpectSlide("more");
    }

    private async Task GoToItsEnd()
    {
        await GoToTheSet(1440, 900);
        await Page.EvaluateAsync("document.querySelector('.set .run').scrollTo({ top: 1e6, behavior: 'instant' })");
        await ExpectOpen(114);
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    [Trait("Verifies", "Y26OTHER-017")]
    public async Task ForAVisitorItsEndLeadsOnToYourTurnAndBackToWhereTheyWere()
    {
        await GoToItsEnd();

        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlide("yours");
        await Page.Keyboard.PressAsync("ArrowUp");

        await ExpectSlide("set");
        await ExpectOpen(114);
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public async Task ItsEndIsTheRarestThingAndAKeyThereGoesNowhere()
    {
        await SignInTheBrowserAsThePlayerOf(_recap);
        await GoToItsEnd();

        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("ArrowUp");

        await ExpectOpen(113);
        await ExpectSlide("set");
    }

    [Theory]
    [InlineData(1440, 900)]
    [InlineData(2560, 1440)]
    [Trait("Verifies", "Y26-021")]
    [Trait("Verifies", "DECK-017")]
    public async Task OneNotchOfTheWheelLeadsFromItsTitleToTheFirstThingAndBackAndOutAtItsTop(int width, int height)
    {
        await GoToTheSet(width, height);
        await Page.Mouse.MoveAsync(width * .7f, height / 2f);

        await Page.Mouse.WheelAsync(0, 100);
        await ExpectOpen(0);
        await ExpectSlide("set");
        await Page.WaitForTimeoutAsync(700);
        await Page.Mouse.WheelAsync(0, 200);
        await Page.WaitForFunctionAsync($"!window.isMoving && {TheOpenOne} > 0");
        await Page.EvaluateAsync("document.querySelector('.set .st').click()");
        await ExpectOpen(0);
        await Page.Mouse.WheelAsync(0, -100);
        await ExpectOpen(-1);
        await Page.WaitForTimeoutAsync(700);
        await Page.Mouse.WheelAsync(0, -100);

        await ExpectSlide("more");
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    [Trait("Verifies", "Y26-022")]
    [Trait("Verifies", "DECK-018")]
    public async Task AThingOpensItsPageAndClosesToWhereYouWereAlsoAfterAReload()
    {
        await GoToTheSet();
        await Press("PageDown", 5);
        var name = await Page.EvaluateAsync<string>($"document.querySelectorAll('.set .st')[{TheOpenOne}].querySelector('strong').textContent.trim()");

        await Page.Locator(".set .st.on").First.ClickAsync(new LocatorClickOptions { Position = new Position { X = 60, Y = 60 } });
        await Expect(Page.Locator("dialog.sh-thing h2")).ToHaveTextAsync(name);
        await Page.ReloadAsync();
        await Expect(Page.Locator("dialog.sh-thing h2")).ToHaveTextAsync(name);
        await Page.GoBackAsync();

        await Expect(Page.Locator("dialog")).ToHaveCountAsync(0);
        await ExpectSlide("set");
        await ExpectOpen(5);
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public async Task AClosedStepOpensItsPageAndIsTheOpenOneAfterIt()
    {
        await GoToTheSet(1440, 900);
        await Press("PageDown", 5);

        await Page.Locator(".set .st").Nth(7).ClickAsync(new LocatorClickOptions { Position = new Position { X = 60, Y = 20 } });
        await Expect(Page.Locator("dialog.sh-thing h2")).ToHaveTextAsync(await Page.EvaluateAsync<string>("document.querySelectorAll('.set .st')[7].querySelector('strong').textContent.trim()"));
        await Page.ReloadAsync();
        await Page.Locator("dialog .x").ClickAsync();

        await ExpectOpen(7);
    }

    [Theory]
    [InlineData(411, 860, 750, 740)]
    [InlineData(750, 740, 411, 860)]
    [InlineData(390, 844, 844, 390)]
    [Trait("Verifies", "Y26-021")]
    [Trait("Verifies", "DECK-017")]
    public async Task FoldingAndTurningKeepTheSameThingOpen(int width, int height, int toWidth, int toHeight)
    {
        await GoToTheSet(width, height);
        await Press("PageDown", 5);
        await Press("PageDown", 11);

        await Page.SetViewportSizeAsync(toWidth, toHeight);

        await ExpectSlide("set");
        await ExpectOpen(11);
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public async Task WhoHasTheOpenOneSitsInTheLightAsFarAsTheVisitorMaySeeThem()
    {
        await GoToTheSet();
        await Expect(Page.Locator(".set .w")).ToHaveCountAsync(2);
        await Press("ArrowDown", 0);
        await Press("ArrowDown", 1);

        await Expect(Page.Locator(".set .st.on strong").First).ToHaveTextAsync("Pump Mashter");
        await Expect(Page.Locator(".set .w[data-q] b:visible")).ToHaveTextAsync(["PLAYERONE", "COMPANION"]);
        await Page.Locator(".set .all").ClickAsync(new LocatorClickOptions { Position = new Position { X = 20, Y = 10 } });

        await Expect(Page.Locator("dialog.sh-thing .and")).ToHaveTextAsync("and 10 more");
        await Expect(Page.Locator("dialog.sh-thing .pr")).ToHaveCountAsync(2);
        await Expect(Page.Locator("dialog.sh-thing .afar svg")).ToHaveCountAsync(10);
        await Page.Locator("dialog.sh-thing .pr").Nth(1).ClickAsync();
        await Expect(Page.Locator("dialog.sh-who h2")).ToHaveTextAsync("COMPANION");
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public async Task OneKindAloneIsWhatIsClimbedAfterItIsChosen()
    {
        await GoToTheSet();

        await Page.Locator(".set .kinds button").Nth(2).ClickAsync();
        await Expect(Page.Locator(".set .hd p:visible")).ToHaveTextAsync("Badges: 1 of 43");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.WaitForFunctionAsync($"{TheOpenOne} === 1 && {WhereItSaysYouAre} === 0");
        await Page.EvaluateAsync("document.querySelector('.set .run').scrollTo({ top: 1e6, behavior: 'instant' })");

        await Page.WaitForFunctionAsync($"{WhereItSaysYouAre} === 42");
        Assert.Equal("badge", await Page.EvaluateAsync<string>($"document.querySelectorAll('.set .st')[{TheOpenOne}].dataset.k"));
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public async Task APressOnTheScaleGoesToTheThingBesideIt()
    {
        await GoToTheSet(1440, 900);

        await Page.Locator(".set .sc").ClickAsync();

        await ExpectOpen(57);
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public async Task WithOneKindChosenAPageClosesOnTheSameThingAlsoAfterAReload()
    {
        await GoToTheSet();
        await Page.Locator(".set .kinds button").Nth(2).ClickAsync();
        await Page.Keyboard.PressAsync("PageDown");
        await Page.WaitForFunctionAsync($"!window.isMoving && {WhereItSaysYouAre} === 5");
        var open = await Page.EvaluateAsync<int>(TheOpenOne);

        await Page.Locator(".set .st").Nth(open).ClickAsync(new LocatorClickOptions { Position = new Position { X = 60, Y = 60 } });
        await Expect(Page.Locator("dialog.sh-thing h2")).ToBeVisibleAsync();
        await Page.ReloadAsync();
        await Page.Locator("dialog .x").ClickAsync();

        Assert.NotEqual(5, open);
        await ExpectOpen(open);
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    public async Task ItsPicturesAreAskedForWhenSomebodyGetsNearIt()
    {
        var asked = new List<string>();
        Page.Request += (_, request) => asked.Add(request.Url);
        await Open(_recap, 390, 844);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Assert.DoesNotContain(asked, address => address.Contains("/small/songs/"));

        await Page.RunAndWaitForRequestAsync(() => GoTo("set"), request => request.Url.EndsWith("/small/songs/Slam.webp"));
        await ExpectSlide("set");
    }

    [Fact]
    [Trait("Verifies", "Y26-021")]
    [Trait("Verifies", "DECK-019")]
    public async Task WithLessMotionTheNextThingIsThereAtOnce()
    {
        await Page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await GoToTheSet();

        await Page.EvaluateAsync("dispatchEvent(new KeyboardEvent('keydown', { key: 'PageDown', cancelable: true }))");
        await Page.EvaluateAsync("new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");

        Assert.Equal(5, await Page.EvaluateAsync<int>(TheOpenOne));
        Assert.Equal(0, await Page.EvaluateAsync<int>("document.getAnimations().length"));
    }

    [Fact]
    [Trait("Verifies", "Y26-019")]
    [Trait("Verifies", "Y26-020")]
    public async Task ADoorOpensItsPageAndStaysLit()
    {
        await Open(_recap, 390, 844);
        await GoTo("more");
        await ExpectSlide("more");

        await Page.Locator(".more .wall button").First.ClickAsync();
        await Expect(Page.Locator("dialog.sh-time h2")).ToHaveTextAsync("Where the time went");
        await Page.Keyboard.PressAsync("Escape");

        await Expect(Page.Locator("dialog")).ToHaveCountAsync(0);
        await Expect(Page.Locator(".more .wall li").First).ToHaveClassAsync("lit");
        await Expect(Page.Locator(".more .wall li.lit")).ToHaveCountAsync(1);
        await ExpectSlide("more");
    }

    [Theory]
    [InlineData(360, 740)]
    [InlineData(1440, 900)]
    [InlineData(844, 390)]
    [Trait("Verifies", "Y26-021")]
    [Trait("Verifies", "DECK-016")]
    public async Task WithoutScriptsAll115CanBeReadOneUnderTheOther(int width, int height)
    {
        await using var browser = await Fixture.Browser.NewContextAsync(new BrowserNewContextOptions
            { BaseURL = Fixture.BaseUrl, JavaScriptEnabled = false, ViewportSize = new ViewportSize { Width = width, Height = height } });
        var page = await browser.NewPageAsync();

        await page.GotoAsync(_recap);

        var seen = await page.EvaluateAsync<int>("""
            () => {
                document.querySelector('.set').style.contentVisibility = 'visible';
                const steps = [...document.querySelectorAll('.set .st')].map(step => step.querySelector('.c > span').getBoundingClientRect());
                const slide = document.querySelector('.set').getBoundingClientRect();
                return steps.filter((step, i) => step.height > 10 && step.right <= innerWidth + 1 && step.bottom <= slide.bottom && (i === 0 || step.top >= steps[i - 1].bottom)).length;
            }
            """);
        Assert.Equal(115, seen);
    }
}
