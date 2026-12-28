using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class RecapSheetTests(E2EAppFixture fixture) : RecapBrowserTestBase(fixture)
{
    private const string BehindTheirKindOfYear = "dialog.sh-year";
    private const string BehindTheirType = "dialog.sh-type";
    private const string SizeOfTheTitleOnTheCard = "document.querySelector('.card h2').style.fontSize";

    private Guid _companion;
    private string _recap = null!;
    private Guid _stranger;

    protected override async Task SeedAsync()
    {
        _companion = await Fixture.Seed.SeedUserAsync("COMPANION");
        _stranger = await Fixture.Seed.SeedUserAsync("STRANGER", false);
        var crew = await Fixture.Seed.SeedCommunityAsync("Example Crew", "Public", _companion);
        _recap = await ARecapOf($$"""
            {
              "facts": [],
              "cover": { "mixes": ["Phoenix2"], "isOnKeyboard": false },
              "numbers": {
                "mixes": [{ "mix": "Phoenix2", "plays": 1, "steps": 1217, "minutes": 2 }], "isOnKeyboard": false, "passes": 1, "grades": { "SSS": 1 },
                "platesOf": "Phoenix2", "plates": { "FairGame": 1 }, "levels": {}, "songs": 1, "charts": 1
              },
              "year": {
                "what": { "is": "TheRebuild", "wonBack": 199, "better": 66, "byDay": [] },
                "players": { "TheDebut": 285, "TheRebuild": 103 }, "known": ["{{_companion}}", "{{_stranger}}"]
              },
              "type": {
                "type": "PumpMashter", "players": { "Regular": 64, "PumpMashter": 57 }, "known": ["{{_stranger}}", "{{_companion}}"],
                "habits": [{ "proof": { "is": "PumpMashter", "timesTheBads": 1.6, "timesTheMisses": 0.7 }, "aheadOf": 0.95 }]
              },
              "card": { "proofs": [{ "is": "PerfectGames", "charts": 3 }] },
              "knownFrom": { "{{crew}}": ["{{_companion}}", "{{_stranger}}"] }
            }
            """);
    }

    private async Task OpenOn(string slide, int width = 390, int height = 844)
    {
        await Page.GotoAsync("/Privacy");
        await Open(_recap, width, height);
        await GoTo(slide);
        await ExpectSlide(slide);
    }

    private Task GoToTheCardAndStopItAsItComesIn()
    {
        return Page.EvaluateAsync("""
            () => new Promise(done => {
                const card = document.querySelector('.card');
                new MutationObserver((_, observer) => {
                    if (!card.classList.contains('in')) return;
                    observer.disconnect();
                    card.getAnimations({ subtree: true }).forEach(animation => animation.pause());
                    done();
                }).observe(card, { attributeFilter: ['class'] });
                document.querySelector('.deck').scrollTo({ top: card.offsetTop, behavior: 'instant' });
            })
            """);
    }

    private async Task OpenThePageBehind(string slide)
    {
        await Page.Locator($".s.{slide} .door").ClickAsync();
        await Expect(Page.Locator($"dialog.sh-{slide}")).ToBeVisibleAsync();
    }

    private async Task CloseItBy(string way)
    {
        if (way == "its X") await Page.Locator("dialog .x").ClickAsync();
        else if (way == "Escape") await Page.Keyboard.PressAsync("Escape");
        else await Page.GoBackAsync();
    }

    [Theory]
    [InlineData("its X", "year")]
    [InlineData("Escape", "year")]
    [InlineData("the back button", "year")]
    [InlineData("the back button", "type")]
    [InlineData("its X", "numbers")]
    [Trait("Verifies", "DECK-018")]
    [Trait("Verifies", "Y26-004")]
    [Trait("Verifies", "Y26-005")]
    [Trait("Verifies", "Y26-025")]
    public async Task APageBehindASlideCoversTheScreenAndClosesThreeWaysToTheSlideItCameFrom(string closedBy, string slide)
    {
        await OpenOn(slide);
        await OpenThePageBehind(slide);

        await Page.WaitForFunctionAsync("""
            () => {
                const { left, top, width, height } = document.querySelector('dialog').getBoundingClientRect();
                return left === 0 && Math.abs(top) < 1 && width >= innerWidth && Math.abs(height - innerHeight) < 1;
            }
            """);
        await Page.Keyboard.PressAsync("ArrowDown");
        await CloseItBy(closedBy);

        await Expect(Page.Locator("dialog")).ToHaveCountAsync(0);
        await ExpectSlide(slide);
        await Expect(Page).ToHaveURLAsync(Fixture.BaseUrl + _recap);
        await Page.WaitForFunctionAsync("!history.state?.sheets?.length");
        await Page.GoBackAsync();
        await Expect(Page).ToHaveURLAsync(Fixture.BaseUrl + "/Privacy");
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task NothingThatScrollsFillsTheWindowSoChromeLeavesItsAddressBarWhereItIs()
    {
        await OpenOn("year");
        Assert.Empty(await WhatScrollsAndFillsTheWindow());

        await OpenThePageBehind("year");
        Assert.Empty(await WhatScrollsAndFillsTheWindow());

        Task<string[]> WhatScrollsAndFillsTheWindow() => Page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('body *')].filter(part => {
                const { left, top, width, height } = part.getBoundingClientRect();
                return /auto|scroll/.test(getComputedStyle(part).overflowY)
                    && Math.abs(left) < 2 && Math.abs(top) < 2
                    && Math.abs(width - innerWidth) < 2 && Math.abs(height - innerHeight) < 2;
            }).map(part => part.className)
            """);
    }

    [Theory]
    [InlineData("its X")]
    [InlineData("the back button")]
    [Trait("Verifies", "DECK-018")]
    public async Task AfterAReloadThePageIsStillOpenAndClosesToTheSlideItCameFrom(string closedBy)
    {
        await OpenOn("type");
        await OpenThePageBehind("type");

        await Page.ReloadAsync();
        await Expect(Page.Locator(BehindTheirType)).ToBeVisibleAsync();
        await CloseItBy(closedBy);

        await Expect(Page.Locator("dialog")).ToHaveCountAsync(0);
        await ExpectSlide("type");
        await Expect(Page).ToHaveURLAsync(Fixture.BaseUrl + _recap);
    }

    [Fact]
    [Trait("Verifies", "DECK-018")]
    public async Task ItsPicturesAreLoadedOnlyOnceItIsOpened()
    {
        var asked = new List<string>();
        Page.Request += (_, request) => asked.Add(request.Url);
        await OpenOn("type");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Assert.DoesNotContain(asked, address => address.Contains("/songs/Slam."));

        await Page.RunAndWaitForRequestAsync(() => OpenThePageBehind("type"),
            request => request.Url.EndsWith("/small/songs/Slam.webp"));
    }

    [Fact]
    [Trait("Verifies", "DECK-019")]
    public async Task WithLessMotionAPageBehindASlideStandsCompleteAtOnce()
    {
        await Page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await OpenOn("type");

        await OpenThePageBehind("type");

        Assert.Equal(0, await Page.EvaluateAsync<int>("document.getAnimations().length"));
        await Expect(Page.Locator(BehindTheirType)).ToHaveClassAsync("sheet sh-type");
    }

    [Theory]
    [InlineData(360, 740)]
    [InlineData(750, 740)]
    [InlineData(844, 390)]
    [InlineData(1920, 1080)]
    [Trait("Verifies", "DECK-017")]
    public async Task FoldingWithAPageOpenFitsItToTheNewScreenAndKeepsTheSlide(int width, int height)
    {
        await OpenOn("year", 411, 860);
        await OpenThePageBehind("year");

        await Page.SetViewportSizeAsync(width, height);

        await Page.WaitForFunctionAsync("""
            () => {
                const page = document.querySelector('dialog'), title = page.querySelector('h2');
                return title.scrollWidth <= title.clientWidth + 1 && page.scrollWidth <= page.clientWidth;
            }
            """);
        await Page.Keyboard.PressAsync("Escape");
        await ExpectSlide("year");
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task ASlideIsFittedBeforeItComesInHoweverSoonSomebodyGetsThere()
    {
        await SignInTheBrowserAsThePlayerOf(_recap);
        await OpenOn("card");
        var gotThereLater = await Page.EvaluateAsync<string>(SizeOfTheTitleOnTheCard);

        await Page.AddInitScriptAsync("window.requestIdleCallback = () => 0;");
        await Page.GotoAsync(_recap);
        await Page.WaitForFunctionAsync("document.querySelector('.life .at') !== null");
        await Page.Keyboard.PressAsync("End");
        await ExpectSlide("card");

        Assert.Equal(gotThereLater, await Page.EvaluateAsync<string>(SizeOfTheTitleOnTheCard));
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task UnfoldingWhileASlideComesInFitsItsTitleAsIfItHadBeenOpenedThatBig()
    {
        await OpenOn("card", 750, 740);
        var openedAnew = await Page.EvaluateAsync<string>(SizeOfTheTitleOnTheCard);

        await Open(_recap, 390, 844);
        await GoToTheCardAndStopItAsItComesIn();
        await Page.SetViewportSizeAsync(750, 740);

        await Page.WaitForFunctionAsync($"size => {SizeOfTheTitleOnTheCard} === size", openedAnew);
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "DECK-015")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task OnlyWhoMaySeeThemReadsANameAndSomebodyWhoTurnsPrivateIsGoneAtOnce()
    {
        var signedOut = await Client.GetStringAsync(_recap);
        Assert.Contains("COMPANION", signedOut);
        foreach (var givesAway in new[] { "STRANGER", _stranger.ToString(), _stranger.ToString().ToUpperInvariant(), "You know" })
            Assert.DoesNotContain(givesAway, signedOut);

        var theirRival = await Fixture.Seed.SeedUserAsync("THEIRRIVAL");
        await Fixture.Seed.SeedRivalAsync(theirRival, _stranger);
        await SignInAs(theirRival);
        Assert.Contains("STRANGER", await Client.GetStringAsync(_recap));

        await Fixture.Seed.SetPublicAsync(_companion, false);
        Assert.DoesNotContain("COMPANION", await Client.GetStringAsync(_recap));
    }

    [Fact]
    [Trait("Verifies", "Y26-007")]
    public async Task TheButtonOnTheCardCopiesTheAddressOfTheRecap()
    {
        await Browser.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await OpenOn("card", 1440, 900);

        await Page.Locator(".card .share").ClickAsync();

        await Expect(Page.Locator(".card .share .done")).ToBeVisibleAsync();
        Assert.Equal(Fixture.BaseUrl + _recap, await Page.EvaluateAsync<string>("navigator.clipboard.readText()"));
        await Expect(Page.Locator(".card .share .ask")).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "Y26-007")]
    [Trait("Verifies", "DECK-018")]
    public async Task TheCardLeadsToThePagesBehindItsTypeAndItsKindOfYear()
    {
        await OpenOn("card");

        await Page.Locator(".card .yr").ClickAsync();
        await Expect(Page.Locator(BehindTheirKindOfYear)).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Page.Locator("dialog")).ToHaveCountAsync(0);
        await Page.Locator(".card h2").ClickAsync();
        await Expect(Page.Locator(BehindTheirType)).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");

        await ExpectSlide("card");
    }
}
